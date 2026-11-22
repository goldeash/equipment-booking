namespace EquipmentBooking.Application.Auth;

/// <summary>Credentials for signing in.</summary>
/// <param name="Email">Work e-mail address, up to 254 characters.</param>
/// <param name="Password">Password, up to 200 characters.</param>
public sealed record SignInRequest(string Email, string Password);
