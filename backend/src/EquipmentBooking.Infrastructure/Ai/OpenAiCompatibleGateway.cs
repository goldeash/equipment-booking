using System.ClientModel;
using System.ClientModel.Primitives;
using System.Globalization;
using EquipmentBooking.Application.Common.Abstractions;
using EquipmentBooking.Application.Common.Errors;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenAI;

namespace EquipmentBooking.Infrastructure.Ai;

/// <summary>
/// Language models of an OpenAI compatible provider (Groq). Each task has a primary and a fallback model: when a
/// call fails with a rate limit, a server error, a network error or a timeout, the next model gets the same
/// conversation. Tool calls requested by the model are executed by the function invoking client.
/// </summary>
public sealed class OpenAiCompatibleGateway : ILanguageModelGateway
{
    /// <summary>Name of the HTTP client used for the provider.</summary>
    public const string HttpClientName = "language-models";

    private readonly LanguageModelOptions _options;
    private readonly ILogger<OpenAiCompatibleGateway> _logger;
    private readonly IHttpClientFactory _httpClients;
    private readonly Dictionary<string, IChatClient> _clients = new(StringComparer.Ordinal);
    private readonly Lock _clientsLock = new();

    public OpenAiCompatibleGateway(IOptions<LanguageModelOptions> options, ILogger<OpenAiCompatibleGateway> logger, IHttpClientFactory httpClients)
    {
        _options = options.Value;
        _logger = logger;
        _httpClients = httpClients;
    }

    public bool IsConfigured => _options.IsConfigured;

    public async Task<ModelCompletion> CompleteAsync(
        ModelTask task,
        IList<ChatMessage> messages,
        ChatOptions options,
        CancellationToken cancellationToken,
        Action? beforeAttempt = null)
    {
        var models = task == ModelTask.Chat
            ? [_options.ChatModel, .. _options.ChatFallbackModels]
            : new[] { _options.PurposeModel, _options.PurposeFallbackModel };

        // One deadline for the whole chain, so the answer time stays bounded even when every model is slow.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(_options.TotalTimeoutSeconds));

        for (var index = 0; index < models.Length && !deadline.IsCancellationRequested; index++)
        {
            var model = models[index];
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));
            beforeAttempt?.Invoke();
            try
            {
                var response = await Client(model).GetResponseAsync(messages, OptionsFor(model, options), timeout.Token);
                return new ModelCompletion(response.Text, model, index > 0, response.Usage?.InputTokenCount, response.Usage?.OutputTokenCount);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                _logger.LogWarning("Model {Model} did not answer in time", model);
            }
            catch (ClientResultException exception)
            {
                // Rate limits and server errors are transient; client errors such as a revoked key, a withdrawn
                // model or a malformed tool call are not, but the next model may still answer.
                _logger.LogWarning("Model {Model} failed with HTTP {Status}: {Reason}", model, exception.Status, ProviderReason(exception));
            }
            catch (HttpRequestException exception)
            {
                _logger.LogWarning(exception, "Model {Model} could not be reached", model);
            }
        }

        throw new ServiceUnavailableException(ErrorCodes.AssistantUnavailable, "The assistant is temporarily unavailable. Please try again in a minute or use the catalogue search.");
    }

    public async Task<double?> ScoreInjectionAsync(string text, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.GuardTimeoutSeconds));
        try
        {
            var response = await Client(_options.GuardModel, withTools: false).GetResponseAsync([new ChatMessage(ChatRole.User, text)], cancellationToken: timeout.Token);
            if (double.TryParse(response.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var score))
            {
                return score;
            }

            _logger.LogWarning("Guard model {Model} returned no score", _options.GuardModel);
        }
        catch (Exception exception) when (exception is OperationCanceledException or ClientResultException or HttpRequestException && !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("Guard model {Model} is unavailable: {Error}", _options.GuardModel, exception.GetType().Name);
        }

        return null;
    }

    /// <summary>Options of one attempt; the output limit is lowered for a model whose provider rejects larger requests.</summary>
    private ChatOptions OptionsFor(string model, ChatOptions options)
    {
        var attempt = options.Clone();
        if (_options.MaxOutputTokensByModel.TryGetValue(model, out var limit) && (attempt.MaxOutputTokens is null || attempt.MaxOutputTokens > limit))
        {
            attempt.MaxOutputTokens = limit;
        }

        return attempt;
    }

    /// <summary>Error message of the provider, for example which rate limit was reached; it never contains the key or the messages.</summary>
    private static string ProviderReason(ClientResultException exception)
    {
        var body = exception.GetRawResponse()?.Content?.ToString() ?? exception.Message;
        return body.Length > 300 ? body[..300] : body;
    }

    private IChatClient Client(string model, bool withTools = true)
    {
        var key = $"{model}|{withTools}";
        lock (_clientsLock)
        {
            if (_clients.TryGetValue(key, out var existing))
            {
                return existing;
            }

            var openAi = new OpenAIClient(
                new ApiKeyCredential(_options.ApiKey!),
                new OpenAIClientOptions
                {
                    Endpoint = new Uri(_options.BaseUrl),
                    RetryPolicy = new ShortRateLimitRetryPolicy(),
                    NetworkTimeout = TimeSpan.FromSeconds(_options.TimeoutSeconds),
                    Transport = new HttpClientPipelineTransport(_httpClients.CreateClient(HttpClientName)),
                });
            var client = openAi.GetChatClient(model).AsIChatClient();
            if (withTools)
            {
                client = new ChatClientBuilder(client)
                    .UseFunctionInvocation(configure: invoking => invoking.MaximumIterationsPerRequest = _options.MaxToolIterations)
                    .Build();
            }

            _clients[key] = client;
            return client;
        }
    }
}
