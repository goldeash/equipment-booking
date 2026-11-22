using EquipmentBooking.Application.Common.Paging;

namespace EquipmentBooking.Application.Loans;

public sealed record LoansQuery : PageQuery
{
    /// <summary>ready (approved, start date reached), active (issued) or overdue; active when omitted.</summary>
    public string State { get; init; } = LoanStates.Active;
}
