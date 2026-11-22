namespace EquipmentBooking.Application.Maintenance;

/// <summary>Maintenance record of an item.</summary>
/// <param name="Id">Identifier of the record.</param>
/// <param name="MaintenanceTypeCode">inspection, repair, calibration or cleaning.</param>
/// <param name="StartDate">First day of the maintenance.</param>
/// <param name="EndDate">Last day (inclusive); null while the end is unknown.</param>
/// <param name="TakesOutOfService">Whether the item cannot be booked during the maintenance.</param>
/// <param name="Description">What is done.</param>
/// <param name="RecordedByName">Administrator who recorded it.</param>
/// <param name="CreatedAt">When it was recorded (UTC).</param>
public sealed record MaintenanceRecordResponse(
    long Id,
    string MaintenanceTypeCode,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool TakesOutOfService,
    string Description,
    string RecordedByName,
    DateTimeOffset CreatedAt);
