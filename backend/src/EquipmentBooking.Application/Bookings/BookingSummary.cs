namespace EquipmentBooking.Application.Bookings;

/// <summary>Booking in the list of the signed in employee.</summary>
/// <param name="Id">Identifier of the booking.</param>
/// <param name="Item">Booked item.</param>
/// <param name="StartDate">First day of the booking.</param>
/// <param name="EndDate">Last day of the booking (inclusive).</param>
/// <param name="Status">requested, approved, declined, cancelled, issued, returned or overdue.</param>
/// <param name="Decision">Current decision; null while the request waits for a decision.</param>
/// <param name="CreatedAt">When the request was made (UTC).</param>
public sealed record BookingSummary(
    long Id,
    BookingItemInfo Item,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    DecisionInfo? Decision,
    DateTimeOffset CreatedAt);
