namespace EquipmentBooking.Application.Notifications;

/// <summary>In-app notification of the signed in user.</summary>
/// <param name="Id">Identifier of the notification.</param>
/// <param name="Type">request_approved, request_declined, return_reminder, loan_overdue, booking_cancelled_by_maintenance, request_expired or booking_not_collected.</param>
/// <param name="Title">Short title.</param>
/// <param name="Body">Message text.</param>
/// <param name="BookingId">Related booking, if any.</param>
/// <param name="CreatedAt">When the notification was created (UTC).</param>
/// <param name="ReadAt">When it was marked as read; null while unread.</param>
public sealed record NotificationResponse(
    long Id,
    string Type,
    string Title,
    string Body,
    long? BookingId,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt);
