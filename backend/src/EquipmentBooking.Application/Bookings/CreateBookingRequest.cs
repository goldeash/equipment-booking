namespace EquipmentBooking.Application.Bookings;

/// <summary>Request for an item for a date range.</summary>
/// <param name="EquipmentItemId">Identifier of the item to book.</param>
/// <param name="StartDate">First day; not in the past.</param>
/// <param name="EndDate">Last day (inclusive); not before the start date.</param>
/// <param name="Purpose">What the item is needed for, 3 to 1000 characters; must not contain personal data.</param>
public sealed record CreateBookingRequest(long EquipmentItemId, DateOnly StartDate, DateOnly EndDate, string Purpose);
