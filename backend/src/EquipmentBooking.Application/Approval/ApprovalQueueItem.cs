using EquipmentBooking.Application.Bookings;

namespace EquipmentBooking.Application.Approval;

/// <summary>Routed request waiting for a decision of the department manager.</summary>
/// <param name="BookingId">Identifier of the routed booking.</param>
/// <param name="Item">Requested item.</param>
/// <param name="ItemValue">Replacement value of the item in EUR.</param>
/// <param name="RequesterId">Identifier of the employee who made the request.</param>
/// <param name="RequesterName">Full name of the employee.</param>
/// <param name="StartDate">First day of the booking.</param>
/// <param name="EndDate">Last day of the booking (inclusive).</param>
/// <param name="Purpose">Purpose stated by the employee.</param>
/// <param name="Reasons">Every reason why the request was routed to the manager.</param>
/// <param name="Summary">Short summary prepared by the AI assistant; null while no assistant is connected.</param>
/// <param name="RequestedAt">When the request was made (UTC).</param>
public sealed record ApprovalQueueItem(
    long BookingId,
    BookingItemInfo Item,
    decimal ItemValue,
    long RequesterId,
    string RequesterName,
    DateOnly StartDate,
    DateOnly EndDate,
    string Purpose,
    IReadOnlyList<RoutingReasonInfo> Reasons,
    string? Summary,
    DateTimeOffset RequestedAt);
