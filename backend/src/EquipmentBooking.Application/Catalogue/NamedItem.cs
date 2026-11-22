namespace EquipmentBooking.Application.Catalogue;

/// <summary>Reference value with an identifier and a name.</summary>
/// <param name="Id">Identifier.</param>
/// <param name="Name">Name.</param>
public sealed record NamedItem(long Id, string Name);
