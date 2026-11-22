namespace EquipmentBooking.Application.Catalogue;

/// <summary>Category of an item as shown on the item card.</summary>
/// <param name="Id">Identifier of the category.</param>
/// <param name="Name">Name of the category.</param>
/// <param name="MaxLoanDays">Longest loan in days that can be approved automatically.</param>
/// <param name="UsageGuidelines">What items of the category may be used for.</param>
/// <param name="IsSpecialised">Requests for specialised items always go to a manager.</param>
public sealed record CategorySummary(long Id, string Name, int MaxLoanDays, string UsageGuidelines, bool IsSpecialised);
