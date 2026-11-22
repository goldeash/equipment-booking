namespace EquipmentBooking.Application.Bookings;

/// <summary>New dates of a requested or approved booking; the request is routed again.</summary>
/// <param name="StartDate">New first day; not in the past.</param>
/// <param name="EndDate">New last day (inclusive); not before the start date.</param>
public sealed record ChangeBookingDatesRequest(DateOnly StartDate, DateOnly EndDate);
