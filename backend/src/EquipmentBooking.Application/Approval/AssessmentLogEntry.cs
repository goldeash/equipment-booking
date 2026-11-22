namespace EquipmentBooking.Application.Approval;

/// <summary>One run of the approval route in the decision log.</summary>
/// <param name="Id">Identifier of the assessment.</param>
/// <param name="BookingId">Assessed booking.</param>
/// <param name="ItemName">Name of the requested item.</param>
/// <param name="InventoryNumber">Inventory number of the requested item.</param>
/// <param name="AssessedAt">When the approval route ran (UTC).</param>
/// <param name="Checks">Result of every policy check with the compared values.</param>
/// <param name="PurposeResult">Result of the purpose check: pending, match, no_match, unavailable or not_run.</param>
/// <param name="Outcome">Outcome of the approval route: pending, approved or routed.</param>
/// <param name="Reasons">Codes of the routing reasons derived from the failed checks and the purpose result.</param>
public sealed record AssessmentLogEntry(
    long Id,
    long BookingId,
    string ItemName,
    string InventoryNumber,
    DateTimeOffset AssessedAt,
    IReadOnlyList<AssessmentCheckInfo> Checks,
    string PurposeResult,
    string Outcome,
    IReadOnlyList<string> Reasons);
