namespace EquipmentBooking.Application.Users;

/// <summary>User account as administrators see it.</summary>
/// <param name="Id">Identifier of the user.</param>
/// <param name="Email">Work e-mail address.</param>
/// <param name="FullName">Full name.</param>
/// <param name="Role">employee, manager or administrator.</param>
/// <param name="DepartmentId">Identifier of the department.</param>
/// <param name="DepartmentName">Name of the department.</param>
/// <param name="IsActive">Whether the user can sign in.</param>
/// <param name="CreatedAt">When the account was created (UTC).</param>
public sealed record UserResponse(
    long Id,
    string Email,
    string FullName,
    string Role,
    long DepartmentId,
    string DepartmentName,
    bool IsActive,
    DateTimeOffset CreatedAt);
