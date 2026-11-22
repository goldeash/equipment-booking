namespace EquipmentBooking.Application.Approval;

/// <summary>Decision of a manager on a routed request.</summary>
/// <param name="Outcome">approved or declined.</param>
/// <param name="Comment">Optional for an approval, required for a decline, up to 1000 characters.</param>
public sealed record DecideRequest(string Outcome, string? Comment);
