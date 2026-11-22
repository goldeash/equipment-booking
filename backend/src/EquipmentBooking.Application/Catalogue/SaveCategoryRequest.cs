namespace EquipmentBooking.Application.Catalogue;

/// <summary>New or changed category.</summary>
/// <param name="Name">Unique name, up to 100 characters.</param>
/// <param name="Description">Optional description, up to 500 characters.</param>
/// <param name="MaxLoanDays">Longest loan in days that can be approved automatically, 1 to 365.</param>
/// <param name="UsageGuidelines">What items of the category may be used for, up to 2000 characters.</param>
/// <param name="IsSpecialised">Requests for specialised items always go to a manager.</param>
/// <param name="AutoApprovalEnabled">Switch for automatic approval in this category.</param>
public sealed record SaveCategoryRequest(
    string Name,
    string? Description,
    int MaxLoanDays,
    string UsageGuidelines,
    bool IsSpecialised,
    bool AutoApprovalEnabled);
