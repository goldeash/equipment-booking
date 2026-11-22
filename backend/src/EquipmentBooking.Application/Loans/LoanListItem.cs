using EquipmentBooking.Application.Bookings;

namespace EquipmentBooking.Application.Loans;

/// <summary>Booking in the loan lists of administrators.</summary>
/// <param name="BookingId">Identifier of the booking.</param>
/// <param name="Item">Booked item.</param>
/// <param name="RequesterName">Full name of the requester; null after anonymisation.</param>
/// <param name="StartDate">First day of the booking.</param>
/// <param name="EndDate">Last day of the booking (inclusive).</param>
/// <param name="Status">approved, issued or overdue.</param>
/// <param name="IssuedAt">When the item was issued; null when it is ready to issue.</param>
/// <param name="DueAt">When the item must be back; null when it is ready to issue.</param>
public sealed record LoanListItem(
    long BookingId,
    BookingItemInfo Item,
    string? RequesterName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Status,
    DateTimeOffset? IssuedAt,
    DateTimeOffset? DueAt);
