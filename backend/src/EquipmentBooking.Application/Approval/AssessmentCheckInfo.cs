namespace EquipmentBooking.Application.Approval;

/// <summary>Result of one policy check with the compared values, for example the item value and the threshold.</summary>
/// <param name="Code">Code of the policy check: organisation_auto_approval, category_auto_approval, value_threshold, not_specialised or max_duration.</param>
/// <param name="Name">Description of the check.</param>
/// <param name="Passed">Whether the check passed.</param>
/// <param name="ObservedValue">Value of the request that was compared: the item value in EUR or the loan length in days; null for switches and flags.</param>
/// <param name="LimitValue">Limit in force at the time of the assessment: the low value threshold or the maximum loan days; null for switches and flags.</param>
public sealed record AssessmentCheckInfo(string Code, string Name, bool Passed, decimal? ObservedValue, decimal? LimitValue);
