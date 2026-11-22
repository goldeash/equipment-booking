namespace EquipmentBooking.Application.Users;

/// <summary>New password of a user, set by an administrator.</summary>
/// <param name="Password">New password, 12 to 128 characters with letters and digits.</param>
public sealed record SetPasswordRequest(string Password);
