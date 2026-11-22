namespace EquipmentBooking.Application.Catalogue;

/// <summary>Equipment category with its loan limit, usage guidelines and approval switches.</summary>
/// <param name="Id">Identifier of the category.</param>
/// <param name="Name">Unique name.</param>
/// <param name="Description">Optional description.</param>
/// <param name="MaxLoanDays">Longest loan in days that can be approved automatically.</param>
/// <param name="UsageGuidelines">What items of the category may be used for; the AI assistant compares the purpose with it.</param>
/// <param name="IsSpecialised">Requests for specialised items always go to a manager.</param>
/// <param name="AutoApprovalEnabled">Switch for automatic approval in this category.</param>
public sealed record CategoryResponse(
    long Id,
    string Name,
    string? Description,
    int MaxLoanDays,
    string UsageGuidelines,
    bool IsSpecialised,
    bool AutoApprovalEnabled);
