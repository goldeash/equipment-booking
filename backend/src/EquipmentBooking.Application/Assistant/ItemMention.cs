namespace EquipmentBooking.Application.Assistant;

/// <summary>Inventory number written in brackets in an answer, with the name written before it.</summary>
/// <param name="InventoryNumber">Inventory number in upper case.</param>
/// <param name="NameBefore">Text before the brackets on the same line, without Markdown.</param>
internal sealed record ItemMention(string InventoryNumber, string NameBefore);
