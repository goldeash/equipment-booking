namespace EquipmentBooking.Application.Maintenance;

/// <summary>New maintenance record of an item.</summary>
/// <param name="MaintenanceTypeCode">inspection, repair, calibration or cleaning.</param>
/// <param name="StartDate">First day of the maintenance.</param>
/// <param name="EndDate">Last day (inclusive); null while the end is unknown; not before the start date.</param>
/// <param name="TakesOutOfService">Whether the item cannot be booked during the maintenance.</param>
/// <param name="Description">What is done, up to 2000 characters.</param>
/// <param name="ConfirmCancellation">Set to true after a 409 maintenance.confirmation_required to cancel the affected bookings.</param>
public sealed record CreateMaintenanceRequest(
    string MaintenanceTypeCode,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool TakesOutOfService,
    string Description,
    bool ConfirmCancellation);
