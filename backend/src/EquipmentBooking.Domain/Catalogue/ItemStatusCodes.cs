namespace EquipmentBooking.Domain.Catalogue;

/// <summary>
/// Effective status of an item shown to users. It is not stored: an item is retired when it has a
/// retirement time, out of service while an out of service maintenance period is active, without
/// free dates when bookings, loans and maintenance take every day of the next
/// <see cref="AvailabilityHorizonDays"/> days, and available otherwise.
/// </summary>
public static class ItemStatusCodes
{
    /// <summary>Number of days from today in which an item needs at least one free day to be available.</summary>
    public const int AvailabilityHorizonDays = 120;

    public const string Available = "available";
    public const string NoFreeDates = "no_free_dates";
    public const string Retired = "retired";
    public const string OutOfService = "out_of_service";
}
