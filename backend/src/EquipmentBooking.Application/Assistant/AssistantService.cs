using System.Diagnostics;
using EquipmentBooking.Application.Common.Abstractions;
using EquipmentBooking.Application.Common.Errors;
using EquipmentBooking.Application.Common.Time;
using EquipmentBooking.Application.Common.Validation;
using FluentValidation;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace EquipmentBooking.Application.Assistant;

/// <summary>
/// Catalogue assistant (US-20, US-21, US-23): validates the conversation, screens the new message for prompt injection, builds
/// the prompt with the current date, lets the model answer with read only catalogue tools and returns the reply
/// with links to the items whose inventory numbers it names. Logs and metrics record lengths, tools, models and times, never message texts.
/// </summary>
public sealed class AssistantService
{
    public const double InjectionThreshold = 0.9;
    private const int MaxReplyLength = AssistantRequestValidator.MaxAssistantMessageLength;

    private readonly ILanguageModelGateway _models;
    private readonly AssistantTools _tools;
    private readonly AssistantItemLinks _links;
    private readonly AssistantAnswerVerifier _verifier;
    private readonly OrganisationCalendar _calendar;
    private readonly AssistantMetrics _metrics;
    private readonly IValidator<AssistantRequest> _validator;
    private readonly ILogger<AssistantService> _logger;

    public AssistantService(
        ILanguageModelGateway models,
        AssistantTools tools,
        AssistantItemLinks links,
        AssistantAnswerVerifier verifier,
        OrganisationCalendar calendar,
        AssistantMetrics metrics,
        IValidator<AssistantRequest> validator,
        ILogger<AssistantService> logger)
    {
        _models = models;
        _tools = tools;
        _links = links;
        _verifier = verifier;
        _calendar = calendar;
        _metrics = metrics;
        _validator = validator;
        _logger = logger;
    }

    public async Task<AssistantReply> ReplyAsync(AssistantRequest request, CancellationToken cancellationToken)
    {
        await _validator.EnsureValidAsync(request, cancellationToken);
        _metrics.RecordMessage();
        if (!_models.IsConfigured)
        {
            _metrics.RecordFailure();
            throw new ServiceUnavailableException(ErrorCodes.AssistantUnavailable, "The assistant is not available. Use the catalogue search instead.");
        }

        var question = request.Messages[^1].Content.Trim();
        if (await IsInjectionAsync(request, question, cancellationToken))
        {
            _metrics.RecordRefusal();
            _logger.LogWarning("Assistant message refused as prompt injection ({Length} characters)", question.Length);
            return new AssistantReply(AssistantPrompts.InjectionRefusal, AssistantOutcomes.Refused, [], [], null, false, null, null);
        }

        var settings = await _calendar.GetSettingsAsync(cancellationToken);
        var today = await _calendar.GetTodayAsync(cancellationToken);
        var messages = new List<ChatMessage> { new(ChatRole.System, AssistantPrompts.CatalogueSystemPrompt(today, settings.TimeZone)) };
        messages.AddRange(request.Messages.Select(message => new ChatMessage(
            message.Role == AssistantRoles.User ? ChatRole.User : ChatRole.Assistant,
            message.Content.Trim())));

        var options = new ChatOptions
        {
            Tools = _tools.Create(),
            ToolMode = ChatToolMode.Auto,
            Temperature = 0.2f,
            MaxOutputTokens = 1200,
        };

        var stopwatch = Stopwatch.StartNew();
        ModelCompletion completion;
        try
        {
            completion = await _models.CompleteAsync(ModelTask.Chat, messages, options, cancellationToken, _tools.Reset);
        }
        catch (ServiceUnavailableException)
        {
            _metrics.RecordFailure();
            _logger.LogWarning("Assistant could not answer: no model available after {Elapsed} ms", stopwatch.ElapsedMilliseconds);
            throw;
        }

        var reply = Clean(completion.Text);
        var inputTokens = completion.InputTokens;
        var outputTokens = completion.OutputTokens;
        var issues = await CheckAsync(question, reply, today, cancellationToken);

        // The searched range and its free items at the time of the last accepted check: a failed correction round can
        // run other searches, and the answer must be judged and rebuilt with the range it was checked against.
        var checkedRange = new CheckedRange(_tools.RequestedFrom, _tools.RequestedTo, [.. _tools.FreeInRequestedRange]);
        var corrected = false;
        if (issues.Count > 0)
        {
            _logger.LogInformation("Assistant draft has {IssueCount} problems ({Kinds}); asking the model to correct it", issues.Count, issues.Select(issue => issue.Kind).Distinct());
            messages.Add(new ChatMessage(ChatRole.Assistant, reply));
            messages.Add(new ChatMessage(ChatRole.System, AssistantPrompts.CorrectionPrompt(issues.Select(issue => issue.Instruction))));
            try
            {
                var correction = await _models.CompleteAsync(ModelTask.Chat, messages, options, cancellationToken);
                var correctedReply = Clean(correction.Text);
                inputTokens = (inputTokens ?? 0) + (correction.InputTokens ?? 0);
                outputTokens = (outputTokens ?? 0) + (correction.OutputTokens ?? 0);
                if (correctedReply.Length > 0 && !AssistantPrompts.EchoesCorrection(correctedReply))
                {
                    reply = correctedReply;
                    completion = correction;
                    corrected = true;
                    issues = await CheckAsync(question, reply, today, cancellationToken);
                    checkedRange = new CheckedRange(_tools.RequestedFrom, _tools.RequestedTo, [.. _tools.FreeInRequestedRange]);
                }
                else
                {
                    _logger.LogWarning("Assistant correction was empty or repeated the check; the draft is kept");
                }
            }
            catch (ServiceUnavailableException)
            {
                _logger.LogWarning("Assistant draft could not be corrected: no model available");
            }

            reply = AssistantAnswerVerifier.CorrectNames(reply, issues);
            reply = await _verifier.ReplaceWrongDateLinesAsync(reply, issues, today, AssistantAnswerVerifier.IsMostlyCyrillic(question), cancellationToken);
            reply = AssistantAnswerVerifier.ReplaceWrongLoanLimitLines(reply, issues);
            if (issues.Any(issue => issue.Kind == AnswerIssueKinds.MissedFreeItems) && checkedRange.From is { } missedFrom && checkedRange.To is { } missedTo)
            {
                // The text still says that nothing is free although the search returned free items: answer with them.
                reply = AssistantPrompts.FreeItemsAnswer(checkedRange.FreeItems, [], missedFrom, missedTo, AssistantAnswerVerifier.IsMostlyCyrillic(question));
            }
            else if (issues.Any(issue => issue.Kind == AnswerIssueKinds.NotFree) && checkedRange.From is { } from && checkedRange.To is { } to)
            {
                // The text still offers taken items: replace it with the facts of the search instead of a contradiction.
                var taken = issues
                    .Where(issue => issue.Kind == AnswerIssueKinds.NotFree)
                    .Select(issue => new AssistantItemReference(0, issue.InventoryNumber, issue.CorrectName ?? issue.InventoryNumber, string.Empty))
                    .ToList();
                var takenNumbers = taken.Select(item => item.InventoryNumber).ToHashSet(StringComparer.OrdinalIgnoreCase);
                var free = checkedRange.FreeItems.Where(item => !takenNumbers.Contains(item.InventoryNumber)).ToList();
                reply = AssistantPrompts.FreeItemsAnswer(free, taken, from, to, AssistantAnswerVerifier.IsMostlyCyrillic(question));
            }

            _metrics.RecordCorrection(issues.Count == 0);
        }

        if (reply.Length == 0)
        {
            reply = "I could not find an answer. Please describe the equipment you need and the dates.";
        }

        stopwatch.Stop();
        var items = await _links.FindMentionedAsync(reply, cancellationToken);
        _metrics.RecordAnswer(stopwatch.ElapsedMilliseconds, completion.UsedFallback, inputTokens, outputTokens, _tools.ToolsUsed);
        _logger.LogInformation(
            "Assistant answered with prompt {PromptVersion} and {Model} (fallback {UsedFallback}) in {Elapsed} ms; question {QuestionLength} characters, history {HistoryCount} messages, tools {Tools}, reply {ReplyLength} characters, corrected {Corrected}, tokens {InputTokens}/{OutputTokens}",
            AssistantPrompts.CatalogueVersion,
            completion.Model,
            completion.UsedFallback,
            stopwatch.ElapsedMilliseconds,
            question.Length,
            request.Messages.Count - 1,
            _tools.ToolsUsed,
            reply.Length,
            corrected,
            inputTokens,
            outputTokens);

        return new AssistantReply(
            reply,
            AssistantOutcomes.Answered,
            items,
            _tools.ToolsUsed,
            completion.Model,
            completion.UsedFallback,
            checkedRange.From,
            checkedRange.To);
    }

    public AssistantMetricsResponse GetMetrics() => _metrics.Snapshot();

    private async Task<IReadOnlyList<AnswerIssue>> CheckAsync(string question, string reply, DateOnly today, CancellationToken cancellationToken)
    {
        var issues = (await _verifier.CheckAsync(question, reply, _tools.ReturnedItems, _tools.RequestedFrom, _tools.RequestedTo, today, _tools.ToolsUsed.Count, cancellationToken)).ToList();
        if (AssistantAnswerVerifier.NothingFreeIssue(question, reply, _tools.ReturnedItems, _tools.FreeInRequestedRange, _tools.RequestedFrom, _tools.RequestedTo, today) is { } nothingFree)
        {
            issues.Add(nothingFree);
        }

        return issues;
    }

    private sealed record CheckedRange(DateOnly? From, DateOnly? To, IReadOnlyList<AssistantItemReference> FreeItems);

    private static string Clean(string text)
    {
        var reply = AssistantAnswerVerifier.NormaliseMarkup(NormalisePunctuation(text)).Trim();
        return reply.Length > MaxReplyLength ? reply[..MaxReplyLength] : reply;
    }

    /// <summary>Replaces typographic dashes, quotes and special spaces of model output with plain characters.</summary>
    internal static string NormalisePunctuation(string text) =>
        text.Replace('–', '-').Replace('—', '-').Replace('‑', '-').Replace('‐', '-')
            .Replace(' ', ' ').Replace(' ', ' ').Replace(' ', ' ')
            .Replace('‘', '\'').Replace('’', '\'').Replace('“', '"').Replace('”', '"');

    /// <summary>
    /// Every message of the conversation goes through the pattern filter, because the client sends the whole history
    /// and could hide instructions in earlier messages; the guard model scores the new question.
    /// </summary>
    private async Task<bool> IsInjectionAsync(AssistantRequest request, string question, CancellationToken cancellationToken)
    {
        if (request.Messages.Any(message => PromptInjectionFilter.IsSuspicious(message.Content)))
        {
            return true;
        }

        var score = await _models.ScoreInjectionAsync(question, cancellationToken);
        return score >= InjectionThreshold;
    }
}
