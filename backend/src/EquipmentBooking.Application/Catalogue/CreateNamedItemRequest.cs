namespace EquipmentBooking.Application.Catalogue;

/// <summary>New location, department or feature.</summary>
/// <param name="Name">Unique name, up to 100 characters.</param>
public sealed record CreateNamedItemRequest(string Name);
