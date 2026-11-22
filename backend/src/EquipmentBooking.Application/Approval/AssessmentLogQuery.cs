using EquipmentBooking.Application.Common.Paging;

namespace EquipmentBooking.Application.Approval;

public sealed record AssessmentLogQuery : PageQuery
{
    /// <summary>Optional outcome filter: pending, approved or routed.</summary>
    public string? Outcome { get; init; }

    /// <summary>Optional first day (UTC) of the assessment time.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Optional last day (UTC) of the assessment time, not before from.</summary>
    public DateOnly? To { get; init; }
}
