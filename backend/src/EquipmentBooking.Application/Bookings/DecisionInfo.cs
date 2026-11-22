namespace EquipmentBooking.Application.Bookings;

/// <summary>Who took the current decision: a manager (with name) or the AI assistant.</summary>
/// <param name="Source">manager or ai_assistant.</param>
/// <param name="Outcome">approved or declined; the assistant only approves.</param>
/// <param name="DecidedByName">Full name of the manager; null for the assistant.</param>
/// <param name="Comment">Comment of the manager.</param>
/// <param name="DecidedAt">When the decision was made (UTC).</param>
public sealed record DecisionInfo(string Source, string Outcome, string? DecidedByName, string? Comment, DateTimeOffset DecidedAt);
