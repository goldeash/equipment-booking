namespace EquipmentBooking.Application.Assistant;

/// <summary>Catalogue item that the assistant looked up while answering, shown as a link next to the reply.</summary>
/// <param name="Id">Identifier of the item.</param>
/// <param name="InventoryNumber">Inventory number.</param>
/// <param name="Name">Name of the item.</param>
/// <param name="CategoryName">Category of the item.</param>
public sealed record AssistantItemReference(long Id, string InventoryNumber, string Name, string CategoryName);
