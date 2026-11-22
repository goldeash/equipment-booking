namespace EquipmentBooking.Application.Auth;

/// <summary>Profile of the signed in user.</summary>
/// <param name="Id">Identifier of the user.</param>
/// <param name="Email">Work e-mail address.</param>
/// <param name="FullName">Full name.</param>
/// <param name="Role">employee, manager or administrator.</param>
/// <param name="DepartmentId">Identifier of the department.</param>
/// <param name="DepartmentName">Name of the department.</param>
/// <param name="PrivacyNoticeAcknowledged">Whether the user has read the privacy notice.</param>
public sealed record CurrentUserResponse(
    long Id,
    string Email,
    string FullName,
    string Role,
    long DepartmentId,
    string DepartmentName,
    bool PrivacyNoticeAcknowledged);
