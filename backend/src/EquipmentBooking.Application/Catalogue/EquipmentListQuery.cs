using EquipmentBooking.Application.Common.Paging;

namespace EquipmentBooking.Application.Catalogue;

/// <summary>Filters of the catalogue search (US-03).</summary>
public sealed record EquipmentListQuery : PageQuery
{
    /// <summary>Optional keyword, up to 100 characters: full text search in the name and the description, and a partial match of the name or the inventory number.</summary>
    public string? Q { get; init; }

    /// <summary>Optional category filter.</summary>
    public long? CategoryId { get; init; }

    /// <summary>Optional location filter.</summary>
    public long? LocationId { get; init; }

    /// <summary>Optional features; an item must have all of them. Repeat the parameter for several features.</summary>
    public long[]? FeatureIds { get; init; }

    /// <summary>First day of a range in which the item must be free; requires availableTo.</summary>
    public DateOnly? AvailableFrom { get; init; }

    /// <summary>Last day (inclusive) of a range in which the item must be free; requires availableFrom.</summary>
    public DateOnly? AvailableTo { get; init; }

    /// <summary>Administrators may include retired items.</summary>
    public bool IncludeRetired { get; init; }

    /// <summary>name, inventoryNumber or value; prefix with "-" for descending order.</summary>
    public string? Sort { get; init; }
}
