namespace EquipmentBooking.Application.Notifications;

/// <summary>Number of unread notifications.</summary>
/// <param name="Count">Number of unread notifications.</param>
public sealed record UnreadCountResponse(int Count);
