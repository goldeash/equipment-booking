namespace EquipmentBooking.Application.Bookings;

/// <summary>Booking with its decision, loan, latest approval assessment and cancellation reason.</summary>
/// <param name="Id">Identifier of the booking.</param>
/// <param name="Item">Booked item.</param>
/// <param name="RequesterId">Identifier of the requester; null after anonymisation.</param>
/// <param name="RequesterName">Full name of the requester; null after anonymisation.</param>
/// <param name="StartDate">First day of the booking.</param>
/// <param name="EndDate">Last day of the booking (inclusive).</param>
/// <param name="Purpose">Purpose stated by the employee.</param>
/// <param name="Status">requested, approved, declined, cancelled, issued, returned or overdue.</param>
/// <param name="Cancellation">Why the booking was cancelled; null unless the status is cancelled.</param>
/// <param name="Decision">Current decision on the request; null while it waits for a decision.</param>
/// <param name="Loan">Issue and return of the item; null before the item is issued.</param>
/// <param name="Routing">Latest run of the approval route.</param>
/// <param name="CreatedAt">When the request was made (UTC).</param>
/// <param name="CanCancel">Whether the signed in user may cancel the booking now.</param>
/// <param name="CanChangeDates">Whether the signed in user may change the dates now.</param>
public sealed record BookingDetails(
    long Id,
    BookingItemInfo Item,
    long? RequesterId,
    string? RequesterName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Purpose,
    string Status,
    CancellationInfo? Cancellation,
    DecisionInfo? Decision,
    LoanInfo? Loan,
    RoutingInfo? Routing,
    DateTimeOffset CreatedAt,
    bool CanCancel,
    bool CanChangeDates);
