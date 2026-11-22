namespace EquipmentBooking.Application.Users;

/// <summary>New user account.</summary>
/// <param name="Email">Unique work e-mail address, up to 254 characters.</param>
/// <param name="FullName">Full name, up to 150 characters.</param>
/// <param name="Role">employee, manager or administrator.</param>
/// <param name="DepartmentId">Identifier of the department.</param>
/// <param name="Password">Initial password, 12 to 128 characters with letters and digits.</param>
public sealed record CreateUserRequest(string Email, string FullName, string Role, long DepartmentId, string Password);
