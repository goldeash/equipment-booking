namespace EquipmentBooking.Application.Catalogue;

/// <summary>Date range for which the booked periods of an item are listed.</summary>
/// <param name="From">First day of the range.</param>
/// <param name="To">Last day of the range (inclusive), not before From and at most 366 days after it.</param>
public sealed record BookedPeriodsQuery(DateOnly From, DateOnly To);
