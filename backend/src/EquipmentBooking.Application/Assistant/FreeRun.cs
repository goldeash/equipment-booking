using EquipmentBooking.Application.Catalogue;

namespace EquipmentBooking.Application.Assistant;

/// <summary>Consecutive days on which an item is free, both days included.</summary>
/// <param name="From">First free day.</param>
/// <param name="To">Last free day.</param>
public sealed record FreeRun(DateOnly From, DateOnly To)
{
    public int Days => To.DayNumber - From.DayNumber + 1;

    /// <summary>
    /// Free runs within a window, computed from the taken periods of the item. A period without an end date
    /// (an overdue loan or open maintenance) blocks every later day.
    /// </summary>
    public static IReadOnlyList<FreeRun> Within(IEnumerable<BookedPeriod> periods, DateOnly from, DateOnly to)
    {
        var runs = new List<FreeRun>();
        var cursor = from;
        foreach (var period in periods.OrderBy(period => period.StartDate))
        {
            if (cursor > to)
            {
                break;
            }

            if (period.EndDate is { } end && end < cursor)
            {
                continue;
            }

            if (period.StartDate > cursor)
            {
                var lastFree = period.StartDate.AddDays(-1);
                runs.Add(new FreeRun(cursor, lastFree < to ? lastFree : to));
            }

            if (period.EndDate is not { } periodEnd)
            {
                return runs;
            }

            var next = periodEnd.AddDays(1);
            if (next > cursor)
            {
                cursor = next;
            }
        }

        if (cursor <= to)
        {
            runs.Add(new FreeRun(cursor, to));
        }

        return runs;
    }
}
