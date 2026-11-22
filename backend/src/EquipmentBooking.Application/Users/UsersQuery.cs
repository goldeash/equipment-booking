using EquipmentBooking.Application.Common.Paging;

namespace EquipmentBooking.Application.Users;

public sealed record UsersQuery : PageQuery
{
    /// <summary>Optional text searched in the name and the e-mail address, up to 100 characters.</summary>
    public string? Q { get; init; }

    /// <summary>Optional role filter: employee, manager or administrator.</summary>
    public string? Role { get; init; }

    /// <summary>Optional department filter.</summary>
    public long? DepartmentId { get; init; }
}
