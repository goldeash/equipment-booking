namespace EquipmentBooking.Application.Bookings;

/// <summary>Why a cancelled booking was cancelled, for example by the requester or because no decision was made in time.</summary>
/// <param name="Code">by_requester, maintenance, request_expired or not_collected.</param>
/// <param name="Name">Description of the reason.</param>
public sealed record CancellationInfo(string Code, string Name);
