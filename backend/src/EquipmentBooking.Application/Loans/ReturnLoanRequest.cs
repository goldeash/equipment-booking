namespace EquipmentBooking.Application.Loans;

/// <summary>Return of an issued item with its condition.</summary>
/// <param name="ConditionCode">Condition at the return: new, good, fair or damaged.</param>
/// <param name="Comment">Required when the item is damaged, up to 1000 characters.</param>
public sealed record ReturnLoanRequest(string ConditionCode, string? Comment);
