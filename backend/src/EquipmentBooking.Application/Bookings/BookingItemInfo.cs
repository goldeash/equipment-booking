namespace EquipmentBooking.Application.Bookings;

/// <summary>Short description of a booked item.</summary>
/// <param name="Id">Identifier of the item.</param>
/// <param name="InventoryNumber">Inventory number printed on the item.</param>
/// <param name="Name">Item name, for example the model.</param>
/// <param name="CategoryName">Name of the category.</param>
public sealed record BookingItemInfo(long Id, string InventoryNumber, string Name, string CategoryName);
