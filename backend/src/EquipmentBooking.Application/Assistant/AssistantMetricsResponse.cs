namespace EquipmentBooking.Application.Assistant;

/// <summary>Usage of the assistant since the start of the running API instance.</summary>
/// <param name="Since">Start of the counting (start of the API instance).</param>
/// <param name="Messages">Messages received, including rejected ones.</param>
/// <param name="Answered">Messages answered by a model.</param>
/// <param name="Refused">Messages rejected by the injection filter or the guard model.</param>
/// <param name="Failed">Messages that no model could answer.</param>
/// <param name="FallbackAnswers">Answers given by the fallback model.</param>
/// <param name="CorrectedAnswers">Answers whose draft failed the check against the database and was written again.</param>
/// <param name="UnresolvedAnswers">Corrected answers that still failed the check; names were fixed by the server and a warning was added.</param>
/// <param name="AverageResponseMilliseconds">Average time to answer, in milliseconds.</param>
/// <param name="MaxResponseMilliseconds">Longest time to answer, in milliseconds.</param>
/// <param name="InputTokens">Prompt tokens used.</param>
/// <param name="OutputTokens">Completion tokens used.</param>
/// <param name="ToolCalls">Calls per tool, most used first.</param>
/// <param name="PurposeChecks">Purpose checks of requests by result: match, no_match or unavailable.</param>
public sealed record AssistantMetricsResponse(
    DateTimeOffset Since,
    long Messages,
    long Answered,
    long Refused,
    long Failed,
    long FallbackAnswers,
    long CorrectedAnswers,
    long UnresolvedAnswers,
    long AverageResponseMilliseconds,
    long MaxResponseMilliseconds,
    long InputTokens,
    long OutputTokens,
    IReadOnlyDictionary<string, long> ToolCalls,
    IReadOnlyDictionary<string, long> PurposeChecks);
