namespace EquipmentBooking.Application.Bookings;

/// <summary>Result of the latest run of the approval route for a booking.</summary>
/// <param name="Outcome">pending, approved or routed.</param>
/// <param name="PurposeResult">pending, match, no_match, unavailable or not_run.</param>
/// <param name="Reasons">Codes of the routing reasons.</param>
/// <param name="Summary">Short summary prepared by the AI assistant; null while no assistant is connected.</param>
/// <param name="AssessedAt">When the approval route ran (UTC).</param>
public sealed record RoutingInfo(string Outcome, string PurposeResult, IReadOnlyList<string> Reasons, string? Summary, DateTimeOffset AssessedAt);
