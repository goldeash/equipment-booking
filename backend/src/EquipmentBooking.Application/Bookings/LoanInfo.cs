namespace EquipmentBooking.Application.Bookings;

/// <summary>Issue and return of the item of a booking.</summary>
/// <param name="IssuedAt">When the item was handed out (UTC).</param>
/// <param name="DueAt">When the item must be back (UTC): the end date at the organisation return time.</param>
/// <param name="ReturnedAt">When the item came back; null while it is on loan.</param>
/// <param name="ReturnConditionCode">Condition recorded at the return.</param>
/// <param name="ReturnComment">Comment at the return; present for a damaged item.</param>
public sealed record LoanInfo(
    DateTimeOffset IssuedAt,
    DateTimeOffset DueAt,
    DateTimeOffset? ReturnedAt,
    string? ReturnConditionCode,
    string? ReturnComment);
