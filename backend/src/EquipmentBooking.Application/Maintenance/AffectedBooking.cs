namespace EquipmentBooking.Application.Maintenance;

/// <summary>Booking that an out of service maintenance period would cancel.</summary>
public sealed record AffectedBooking(long BookingId, DateOnly StartDate, DateOnly EndDate, string Status, string? RequesterName);
