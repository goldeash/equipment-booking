namespace EquipmentBooking.Application.Catalogue;

/// <summary>Item card with category, location, features and effective status.</summary>
/// <param name="Id">Identifier of the item.</param>
/// <param name="InventoryNumber">Inventory number printed on the item.</param>
/// <param name="Name">Item name, for example the model.</param>
/// <param name="Description">Optional description.</param>
/// <param name="Category">Category with its loan limit and usage guidelines.</param>
/// <param name="Location">Where the item is kept.</param>
/// <param name="Value">Replacement value in EUR.</param>
/// <param name="ConditionCode">new, good, fair or damaged.</param>
/// <param name="Status">Effective status: available, out_of_service or retired.</param>
/// <param name="IsSpecialised">Item level flag; the item is also specialised when its category is.</param>
/// <param name="Features">Searchable features.</param>
/// <param name="RetiredAt">When the item was retired; null while it is in use.</param>
public sealed record EquipmentDetails(
    long Id,
    string InventoryNumber,
    string Name,
    string? Description,
    CategorySummary Category,
    NamedItem Location,
    decimal Value,
    string ConditionCode,
    string Status,
    bool IsSpecialised,
    IReadOnlyList<NamedItem> Features,
    DateTimeOffset? RetiredAt);
