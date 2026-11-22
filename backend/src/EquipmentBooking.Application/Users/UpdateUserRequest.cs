namespace EquipmentBooking.Application.Users;

/// <summary>Changed user account.</summary>
/// <param name="FullName">Full name, up to 150 characters.</param>
/// <param name="Role">employee, manager or administrator; a role change ends the sessions of the user.</param>
/// <param name="DepartmentId">Identifier of the department.</param>
/// <param name="IsActive">Inactive users cannot sign in.</param>
public sealed record UpdateUserRequest(string FullName, string Role, long DepartmentId, bool IsActive);
