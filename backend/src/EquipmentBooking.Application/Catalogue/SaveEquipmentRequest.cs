namespace EquipmentBooking.Application.Catalogue;

/// <summary>New or changed item.</summary>
/// <param name="InventoryNumber">Unique inventory number, up to 30 letters, digits and hyphens.</param>
/// <param name="Name">Item name, up to 150 characters.</param>
/// <param name="Description">Optional description, up to 2000 characters.</param>
/// <param name="CategoryId">Identifier of the category.</param>
/// <param name="LocationId">Identifier of the location.</param>
/// <param name="Value">Replacement value in EUR, not negative, two decimals.</param>
/// <param name="ConditionCode">new, good, fair or damaged.</param>
/// <param name="IsSpecialised">Marks the item as specialised even if its category is not.</param>
/// <param name="FeatureIds">Identifiers of up to 20 features.</param>
public sealed record SaveEquipmentRequest(
    string InventoryNumber,
    string Name,
    string? Description,
    long CategoryId,
    long LocationId,
    decimal Value,
    string ConditionCode,
    bool IsSpecialised,
    long[]? FeatureIds);
