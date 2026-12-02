using System.Text.Json;
using EquipmentBooking.Application.Assistant;
using EquipmentBooking.Application.Common.Abstractions;
using EquipmentBooking.Application.Common.Errors;
using EquipmentBooking.Domain.Approval;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace EquipmentBooking.Infrastructure.Ai;

/// <summary>
/// Purpose check of the approval route with a language model: the model compares the stated purpose with the
/// usage guidelines of the category and answers with a JSON object. Only the purpose and the category data are
/// sent. Any failure, an unreadable answer or a flagged injection yields "unavailable" or "no match", so the
/// request goes to the department manager; the assessor can approve a routine request but never decline one.
/// </summary>
public sealed class LlmPurposeAssessor : IPurposeAssessor
{
    private const int MaxSummaryLength = 300;

    private readonly ILanguageModelGateway _models;
    private readonly AssistantMetrics _metrics;
    private readonly ILogger<LlmPurposeAssessor> _logger;

    public LlmPurposeAssessor(ILanguageModelGateway models, AssistantMetrics metrics, ILogger<LlmPurposeAssessor> logger)
    {
        _models = models;
        _metrics = metrics;
        _logger = logger;
    }

    public async Task<PurposeAssessment> AssessAsync(PurposeCheckRequest request, CancellationToken cancellationToken)
    {
        var assessment = await RunAsync(request, cancellationToken);
        _metrics.RecordPurposeCheck(assessment.Result);
        _logger.LogInformation("Purpose check result {Result} with {Model}", assessment.Result, assessment.ModelName ?? "none");
        return assessment;
    }

    private async Task<PurposeAssessment> RunAsync(PurposeCheckRequest request, CancellationToken cancellationToken)
    {
        if (PromptInjectionFilter.IsSuspicious(request.Purpose))
        {
            return new PurposeAssessment(PurposeResults.NoMatch, "The purpose contains instructions for the assistant.", null, AssistantPrompts.PurposeCheckVersion);
        }

        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, AssistantPrompts.PurposeCheckSystemPrompt),
            new(ChatRole.User, AssistantPrompts.PurposeCheckUserPrompt(request.CategoryName, request.UsageGuidelines, request.ItemName, request.Purpose)),
        };
        var options = new ChatOptions { ResponseFormat = ChatResponseFormat.Json, Temperature = 0f, MaxOutputTokens = 400 };

        ModelCompletion completion;
        try
        {
            completion = await _models.CompleteAsync(ModelTask.PurposeCheck, messages, options, cancellationToken);
        }
        catch (ServiceUnavailableException)
        {
            return PurposeAssessment.Unavailable;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            // The purpose check must never break the booking: any failure routes the request to a manager.
            _logger.LogWarning("Purpose check failed: {Error}", exception.GetType().Name);
            return PurposeAssessment.Unavailable;
        }

        return Parse(completion);
    }

    private PurposeAssessment Parse(ModelCompletion completion)
    {
        try
        {
            using var document = JsonDocument.Parse(completion.Text);
            var result = document.RootElement.GetProperty("result").GetString();
            var reason = document.RootElement.TryGetProperty("reason", out var reasonElement) ? reasonElement.GetString() : null;
            if (result is PurposeResults.Match or PurposeResults.NoMatch)
            {
                var summary = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
                if (summary is { Length: > MaxSummaryLength })
                {
                    summary = summary[..MaxSummaryLength];
                }

                return new PurposeAssessment(result, summary, completion.Model, AssistantPrompts.PurposeCheckVersion);
            }
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            _logger.LogWarning("Purpose check answer of {Model} could not be read", completion.Model);
        }

        return PurposeAssessment.Unavailable;
    }
}
