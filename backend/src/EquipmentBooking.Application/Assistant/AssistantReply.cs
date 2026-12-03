namespace EquipmentBooking.Application.Assistant;

/// <summary>Reply of the assistant.</summary>
/// <param name="Reply">Text of the reply in Markdown.</param>
/// <param name="Outcome">answered when the model replied, refused when the message was rejected before it reached the model.</param>
/// <param name="Items">Existing catalogue items whose inventory numbers the reply names, in the order of the text, at most 6, for links in the user interface.</param>
/// <param name="ToolsUsed">Names of the tools the model called to answer, in order.</param>
/// <param name="Model">Model that produced the reply; null for a refusal.</param>
/// <param name="UsedFallback">True when the primary model was unavailable and the fallback model answered.</param>
/// <param name="AvailableFrom">First day of the range the assistant searched for, to prefill the booking form; null when it searched without dates.</param>
/// <param name="AvailableTo">Last day of that range, inclusive.</param>
public sealed record AssistantReply(
    string Reply,
    string Outcome,
    IReadOnlyList<AssistantItemReference> Items,
    IReadOnlyList<string> ToolsUsed,
    string? Model,
    bool UsedFallback,
    DateOnly? AvailableFrom,
    DateOnly? AvailableTo);
