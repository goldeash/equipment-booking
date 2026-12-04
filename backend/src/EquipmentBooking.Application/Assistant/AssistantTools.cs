using System.ComponentModel;
using EquipmentBooking.Application.Catalogue;
using EquipmentBooking.Application.Common.Errors;
using EquipmentBooking.Application.Common.Paging;
using EquipmentBooking.Application.Common.Time;
using EquipmentBooking.Domain.Catalogue;
using FluentValidation;
using Microsoft.Extensions.AI;

namespace EquipmentBooking.Application.Assistant;

/// <summary>
/// Tools the model may call while answering. Every tool is read only and uses the same queries and access rules
/// as the catalogue pages; errors are returned to the model as text so it can explain them or ask again.
/// Free days are computed by the server, so the model never has to derive them from booked periods.
/// One instance serves one request and records the tools it used, the items it returned and the dates of the
/// last search.
/// </summary>
public sealed class AssistantTools
{
    public const int MaxItems = 6;
    public const int AvailabilityWindowDays = ItemStatusCodes.AvailabilityHorizonDays;
    private const int MaxPeriodDays = 120;
    private const int MaxRankedItems = PageQuery.MaxPageSize;
    private const int MaxFreeRunsShown = 8;

    public static readonly IReadOnlyList<string> SortOptions = ["name", "-name", "value", "-value", "earliestFree", "longestFreeRun"];

    private readonly EquipmentQueries _equipment;
    private readonly CatalogueAdminService _catalogue;
    private readonly ReferenceDataService _references;
    private readonly OrganisationCalendar _calendar;
    private readonly List<string> _toolsUsed = [];
    private readonly Dictionary<long, AssistantItemReference> _returnedItems = [];

    public AssistantTools(EquipmentQueries equipment, CatalogueAdminService catalogue, ReferenceDataService references, OrganisationCalendar calendar)
    {
        _equipment = equipment;
        _catalogue = catalogue;
        _references = references;
        _calendar = calendar;
    }

    public IReadOnlyList<string> ToolsUsed => _toolsUsed;

    /// <summary>Items that the tools returned during this answer.</summary>
    public IReadOnlyCollection<AssistantItemReference> ReturnedItems => _returnedItems.Values;

    /// <summary>Date range of the last search with dates, used to prefill the booking form and to verify the answer.</summary>
    public DateOnly? RequestedFrom { get; private set; }

    public DateOnly? RequestedTo { get; private set; }

    /// <summary>Discards what a failed model attempt collected, before the next model of the chain starts.</summary>
    public void Reset()
    {
        _toolsUsed.Clear();
        _returnedItems.Clear();
        RequestedFrom = null;
        RequestedTo = null;
    }

    public IList<AITool> Create() =>
    [
        AIFunctionFactory.Create(SearchCatalogueAsync, "search_catalogue", "Searches the equipment catalogue with every filter of the catalogue page. Returns one page of up to 6 items with value, status, the first free day and the longest free run in the next 120 days; can sort by name, value, earliest free day or longest free run over all matching items."),
        AIFunctionFactory.Create(GetItemDetailsAsync, "get_item_details", "Returns the description, features, category rules (longest loan, usage guidelines), status and the free periods of one item in the next 120 days."),
        AIFunctionFactory.Create(GetBookedPeriodsAsync, "get_booked_periods", "Returns the taken periods (booked, overdue or in maintenance) and the free periods of one item in a date range."),
        AIFunctionFactory.Create(ListCategoriesAsync, "list_categories", "Returns all equipment categories with the longest loan in days, whether they are specialised and their usage guidelines."),
        AIFunctionFactory.Create(ListLocationsAndFeaturesAsync, "list_locations_and_features", "Returns the names of all locations and all features that search_catalogue can filter by."),
    ];

    [Description("Searches the catalogue.")]
    public async Task<object> SearchCatalogueAsync(
        [Description("Keyword in English, because the catalogue is in English, such as camera, headset or projector; translate words of other languages; empty to list all items.")] string? keyword = null,
        [Description("Exact or partial category name, for example Cameras.")] string? category = null,
        [Description("Exact or partial location name, for example Floor 3 media room.")] string? location = null,
        [Description("Comma separated feature names that an item must all have, for example HDMI, 4K.")] string? features = null,
        [Description("First day the item must be free, YYYY-MM-DD. Give it together with availableTo.")] string? availableFrom = null,
        [Description("Last day the item must be free, YYYY-MM-DD, inclusive.")] string? availableTo = null,
        [Description("Order: name, -name, value (cheapest first), -value (most expensive first), earliestFree, longestFreeRun. Default name.")] string? sort = null,
        [Description("Page number, starting at 1, to see more items.")] int page = 1,
        CancellationToken cancellationToken = default)
    {
        _toolsUsed.Add("search_catalogue");
        if (!TryParseRange(availableFrom, availableTo, out var from, out var to, out var rangeError))
        {
            return new { error = rangeError };
        }

        var order = string.IsNullOrWhiteSpace(sort) ? "name" : sort.Trim();
        if (!SortOptions.Contains(order))
        {
            return new { error = $"Unknown sort '{sort}'. Use one of: {string.Join(", ", SortOptions)}." };
        }

        var filters = await ResolveFiltersAsync(category, location, features, cancellationToken);
        if (filters.Error is not null)
        {
            return filters.Error;
        }

        var pageNumber = Math.Max(page, 1);
        var rankByFreeDays = order is "earliestFree" or "longestFreeRun";
        var query = new EquipmentListQuery
        {
            Q = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim(),
            CategoryId = filters.CategoryId,
            LocationId = filters.LocationId,
            FeatureIds = filters.FeatureIds,
            AvailableFrom = from,
            AvailableTo = to,
            Sort = rankByFreeDays ? null : order,
            Page = rankByFreeDays ? 1 : pageNumber,
            PageSize = rankByFreeDays ? MaxRankedItems : MaxItems,
        };

        try
        {
            var result = await _equipment.SearchAsync(query, cancellationToken);
            if (from is not null)
            {
                RequestedFrom = from;
                RequestedTo = to;
            }

            var today = await _calendar.GetTodayAsync(cancellationToken);
            var windowEnd = today.AddDays(AvailabilityWindowDays - 1);
            var periods = await _equipment.GetBookedPeriodsAsync(
                [.. result.Items.Select(item => item.Id)],
                new BookedPeriodsQuery(today, windowEnd),
                cancellationToken);
            var rows = result.Items
                .Select(item => (Item: item, Runs: FreeRun.Within(periods[item.Id], today, windowEnd)))
                .ToList();

            if (rankByFreeDays)
            {
                rows = order == "earliestFree"
                    ? [.. rows.OrderBy(row => row.Runs.Count == 0 ? DateOnly.MaxValue : row.Runs[0].From).ThenBy(row => row.Item.Name)]
                    : [.. rows.OrderByDescending(row => row.Runs.Count == 0 ? 0 : row.Runs.Max(run => run.Days)).ThenBy(row => row.Item.Name)];
                rows = [.. rows.Skip((pageNumber - 1) * MaxItems).Take(MaxItems)];
            }

            foreach (var row in rows)
            {
                _returnedItems[row.Item.Id] = new AssistantItemReference(row.Item.Id, row.Item.InventoryNumber, row.Item.Name, row.Item.CategoryName);
            }

            var totalMatches = result.TotalCount;
            return new
            {
                totalMatches,
                rankedItems = rankByFreeDays ? Math.Min(totalMatches, MaxRankedItems) : (int?)null,
                page = pageNumber,
                totalPages = (int)Math.Ceiling((rankByFreeDays ? Math.Min(totalMatches, MaxRankedItems) : totalMatches) / (double)MaxItems),
                freeDaysChecked = new { from = today, to = windowEnd },
                hint = totalMatches == 0 ? await EmptyResultHintAsync(query, from, to, cancellationToken) : null,
                items = rows.Select(row => new
                {
                    row.Item.Id,
                    row.Item.InventoryNumber,
                    row.Item.Name,
                    category = row.Item.CategoryName,
                    location = row.Item.LocationName,
                    valueEur = row.Item.Value,
                    row.Item.Status,
                    row.Item.Features,
                    firstFreeDay = row.Runs.Count == 0 ? (DateOnly?)null : row.Runs[0].From,
                    longestFreeRun = Describe(row.Runs.OrderByDescending(run => run.Days).FirstOrDefault(), windowEnd),
                }),
            };
        }
        catch (ValidationException exception)
        {
            return new { error = string.Join(" ", exception.Errors.Select(error => error.ErrorMessage)) };
        }
    }

    [Description("Returns the details of one item.")]
    public async Task<object> GetItemDetailsAsync(
        [Description("Identifier of the item from search_catalogue.")] long itemId,
        CancellationToken cancellationToken = default)
    {
        _toolsUsed.Add("get_item_details");
        try
        {
            var item = await _equipment.GetAsync(itemId, cancellationToken);
            var today = await _calendar.GetTodayAsync(cancellationToken);
            var windowEnd = today.AddDays(AvailabilityWindowDays - 1);
            var periods = await _equipment.GetBookedPeriodsAsync(item.Id, new BookedPeriodsQuery(today, windowEnd), cancellationToken);
            _returnedItems[item.Id] = new AssistantItemReference(item.Id, item.InventoryNumber, item.Name, item.Category.Name);
            return new
            {
                item.Id,
                item.InventoryNumber,
                item.Name,
                item.Description,
                category = item.Category.Name,
                longestLoanDays = item.Category.MaxLoanDays,
                usageGuidelines = item.Category.UsageGuidelines,
                specialised = item.IsSpecialised || item.Category.IsSpecialised,
                location = item.Location.Name,
                valueEur = item.Value,
                condition = item.ConditionCode,
                item.Status,
                features = item.Features.Select(feature => feature.Name),
                freeDaysChecked = new { from = today, to = windowEnd },
                freePeriods = FreePeriods(periods, today, windowEnd),
            };
        }
        catch (NotFoundException)
        {
            return new { error = $"Item {itemId} does not exist." };
        }
    }

    [Description("Returns the taken and free periods of one item.")]
    public async Task<object> GetBookedPeriodsAsync(
        [Description("Identifier of the item from search_catalogue.")] long itemId,
        [Description("First day to check, YYYY-MM-DD.")] string from,
        [Description("Last day to check, YYYY-MM-DD, at most 120 days after from.")] string to,
        CancellationToken cancellationToken = default)
    {
        _toolsUsed.Add("get_booked_periods");
        if (!TryParseRange(from, to, out var start, out var end, out var rangeError) || start is null || end is null)
        {
            return new { error = rangeError ?? "Both from and to are required." };
        }

        try
        {
            var periods = await _equipment.GetBookedPeriodsAsync(itemId, new BookedPeriodsQuery(start.Value, end.Value), cancellationToken);
            return new
            {
                itemId,
                checkedFrom = start,
                checkedTo = end,
                takenPeriods = periods.Select(period => new { period.StartDate, endDate = period.EndDate, kind = period.Kind }),
                freePeriods = FreePeriods(periods, start.Value, end.Value),
            };
        }
        catch (NotFoundException)
        {
            return new { error = $"Item {itemId} does not exist." };
        }
        catch (ValidationException exception)
        {
            return new { error = string.Join(" ", exception.Errors.Select(error => error.ErrorMessage)) };
        }
    }

    [Description("Lists the equipment categories.")]
    public async Task<object> ListCategoriesAsync(CancellationToken cancellationToken = default)
    {
        _toolsUsed.Add("list_categories");
        var categories = await _catalogue.GetCategoriesAsync(cancellationToken);
        return categories.Select(category => new
        {
            category.Name,
            longestLoanDays = category.MaxLoanDays,
            specialised = category.IsSpecialised,
            category.UsageGuidelines,
        });
    }

    [Description("Lists the locations and features.")]
    public async Task<object> ListLocationsAndFeaturesAsync(CancellationToken cancellationToken = default)
    {
        _toolsUsed.Add("list_locations_and_features");
        var locations = await _references.GetLocationsAsync(cancellationToken);
        var features = await _references.GetFeaturesAsync(cancellationToken);
        return new { locations = locations.Select(item => item.Name), features = features.Select(item => item.Name) };
    }

    private static object? Describe(FreeRun? run, DateOnly windowEnd) =>
        run is null ? null : new { from = run.From, to = run.To, days = run.Days, continuesAfterCheckedRange = run.To == windowEnd };

    private static object FreePeriods(IEnumerable<BookedPeriod> periods, DateOnly from, DateOnly to)
    {
        var runs = FreeRun.Within(periods, from, to);
        return new
        {
            count = runs.Count,
            periods = runs.Take(MaxFreeRunsShown).Select(run => new { from = run.From, to = run.To, days = run.Days }),
        };
    }

    private async Task<string> EmptyResultHintAsync(EquipmentListQuery query, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var withoutDates = from is null
            ? 0
            : (await _equipment.SearchAsync(query with { AvailableFrom = null, AvailableTo = null, Sort = null, Page = 1, PageSize = 1 }, cancellationToken)).TotalCount;
        return withoutDates == 0
            ? "The catalogue has no item that matches this search on any dates. Say that the catalogue does not have such an item, or search again with fewer filters."
            : $"Matching items exist, but none is free for the whole range of {to!.Value.DayNumber - from!.Value.DayNumber + 1} days. Compare the range with the longest loan of the category from list_categories, or search without dates and use firstFreeDay and longestFreeRun to suggest other dates.";
    }

    private async Task<SearchFilters> ResolveFiltersAsync(string? category, string? location, string? features, CancellationToken cancellationToken)
    {
        var filters = new SearchFilters();
        if (!string.IsNullOrWhiteSpace(category))
        {
            var categories = await _catalogue.GetCategoriesAsync(cancellationToken);
            var match = categories.FirstOrDefault(item => item.Name.Contains(category.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                return new SearchFilters { Error = new { error = $"No category matches '{category}'.", categories = categories.Select(item => item.Name) } };
            }

            filters = filters with { CategoryId = match.Id };
        }

        if (!string.IsNullOrWhiteSpace(location))
        {
            var locations = await _references.GetLocationsAsync(cancellationToken);
            var match = locations.FirstOrDefault(item => item.Name.Contains(location.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                return new SearchFilters { Error = new { error = $"No location matches '{location}'.", locations = locations.Select(item => item.Name) } };
            }

            filters = filters with { LocationId = match.Id };
        }

        if (!string.IsNullOrWhiteSpace(features))
        {
            var known = await _references.GetFeaturesAsync(cancellationToken);
            var ids = new List<long>();
            foreach (var name in features.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var match = known.FirstOrDefault(item => item.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    ?? known.FirstOrDefault(item => item.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
                if (match is null)
                {
                    return new SearchFilters { Error = new { error = $"No feature matches '{name}'.", features = known.Select(item => item.Name) } };
                }

                ids.Add(match.Id);
            }

            filters = filters with { FeatureIds = [.. ids] };
        }

        return filters;
    }

    private static bool TryParseRange(string? from, string? to, out DateOnly? start, out DateOnly? end, out string? error)
    {
        start = null;
        end = null;
        error = null;
        if (string.IsNullOrWhiteSpace(from) && string.IsNullOrWhiteSpace(to))
        {
            return true;
        }

        if (!DateOnly.TryParseExact(from, "yyyy-MM-dd", out var parsedFrom) || !DateOnly.TryParseExact(to, "yyyy-MM-dd", out var parsedTo))
        {
            error = "Give both dates in the format YYYY-MM-DD.";
            return false;
        }

        if (parsedTo < parsedFrom || parsedTo.DayNumber - parsedFrom.DayNumber > MaxPeriodDays)
        {
            error = $"The last day must not be before the first day and the range must not exceed {MaxPeriodDays} days.";
            return false;
        }

        start = parsedFrom;
        end = parsedTo;
        return true;
    }

    private sealed record SearchFilters
    {
        public long? CategoryId { get; init; }

        public long? LocationId { get; init; }

        public long[]? FeatureIds { get; init; }

        public object? Error { get; init; }
    }
}
