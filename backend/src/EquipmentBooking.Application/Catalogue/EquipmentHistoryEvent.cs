namespace EquipmentBooking.Application.Catalogue;

/// <summary>Event in the history of an item (US-32).</summary>
/// <param name="OccurredAt">When the event happened (UTC).</param>
/// <param name="Kind">issued, returned, maintenance or condition.</param>
/// <param name="Summary">Description of the event.</param>
/// <param name="BookingId">Related booking, if any.</param>
public sealed record EquipmentHistoryEvent(DateTimeOffset OccurredAt, string Kind, string Summary, long? BookingId);
