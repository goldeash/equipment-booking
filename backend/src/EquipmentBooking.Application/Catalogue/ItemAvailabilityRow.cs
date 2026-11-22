using EquipmentBooking.Domain.Catalogue;

namespace EquipmentBooking.Application.Catalogue;

/// <summary>An item with the availability facts that the database computes for its effective status.</summary>
internal sealed class ItemAvailabilityRow
{
    public required EquipmentItem Item { get; init; }

    /// <summary>An out of service maintenance period is active today.</summary>
    public required bool OutOfService { get; init; }

    /// <summary>At least one day from today to the availability horizon is free.</summary>
    public required bool HasFreeDay { get; init; }
}
