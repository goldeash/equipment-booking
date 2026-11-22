namespace EquipmentBooking.Application.Auth;

/// <summary>Access token for the Authorization header and the profile of the signed in user.</summary>
/// <param name="AccessToken">JWT for the Authorization header; keep it in memory only.</param>
/// <param name="AccessTokenExpiresAt">When the access token expires (UTC), 15 minutes after it was issued.</param>
/// <param name="User">Profile of the signed in user.</param>
public sealed record SessionResponse(string AccessToken, DateTimeOffset AccessTokenExpiresAt, CurrentUserResponse User);
