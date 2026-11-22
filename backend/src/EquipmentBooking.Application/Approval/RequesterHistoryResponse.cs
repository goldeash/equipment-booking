namespace EquipmentBooking.Application.Approval;

/// <summary>Return history of a requester shown to the manager (US-12); never sent to the language model.</summary>
/// <param name="RequesterId">Identifier of the requester.</param>
/// <param name="RequesterName">Full name of the requester.</param>
/// <param name="LoanCount">Number of loans of the requester, anonymised loans excluded.</param>
/// <param name="LateReturnCount">Number of loans returned after the due time.</param>
/// <param name="LastLateReturnAt">When the last late return happened; null if none.</param>
public sealed record RequesterHistoryResponse(long RequesterId, string RequesterName, int LoanCount, int LateReturnCount, DateTimeOffset? LastLateReturnAt);
