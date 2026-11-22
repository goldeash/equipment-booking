namespace EquipmentBooking.Application.Catalogue;

/// <summary>Reference value with a stable code and a display name.</summary>
/// <param name="Code">Stable code.</param>
/// <param name="Name">Display name.</param>
public sealed record CodeNameItem(string Code, string Name);
