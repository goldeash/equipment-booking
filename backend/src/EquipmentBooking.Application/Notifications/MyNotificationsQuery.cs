using EquipmentBooking.Application.Common.Paging;

namespace EquipmentBooking.Application.Notifications;

public sealed record MyNotificationsQuery : PageQuery
{
    /// <summary>Only notifications that are not marked as read.</summary>
    public bool UnreadOnly { get; init; }
}
