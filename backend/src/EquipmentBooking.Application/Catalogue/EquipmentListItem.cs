namespace EquipmentBooking.Application.Catalogue;

/// <summary>Item in the catalogue search result.</summary>
/// <param name="Id">Identifier of the item.</param>
/// <param name="InventoryNumber">Inventory number printed on the item.</param>
/// <param name="Name">Item name, for example the model.</param>
/// <param name="CategoryId">Identifier of the category.</param>
/// <param name="CategoryName">Name of the category.</param>
/// <param name="LocationId">Identifier of the location.</param>
/// <param name="LocationName">Name of the location.</param>
/// <param name="Value">Replacement value in EUR.</param>
/// <param name="ConditionCode">new, good, fair or damaged.</param>
/// <param name="Status">Effective status today: available, out_of_service or retired.</param>
/// <param name="IsSpecialised">Whether the item or its category is specialised.</param>
/// <param name="Features">Names of the features.</param>
public sealed record EquipmentListItem(
    long Id,
    string InventoryNumber,
    string Name,
    long CategoryId,
    string CategoryName,
    long LocationId,
    string LocationName,
    decimal Value,
    string ConditionCode,
    string Status,
    bool IsSpecialised,
    IReadOnlyList<string> Features);
