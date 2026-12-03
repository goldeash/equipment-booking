using System.ComponentModel;
using EquipmentBooking.Application.Catalogue;
using EquipmentBooking.Application.Common.Errors;
using FluentValidation;
using Microsoft.Extensions.AI;

namespace EquipmentBooking.Application.Assistant;

/// <summary>
/// Tools the model may call while answering. Every tool is read only and uses the same queries and access rules
/// as the catalogue pages; errors are returned to the model as text so it can explain them or ask again.
/// One instance serves one request and records the tools it used and the dates of the last search.
/// </summary>
public sealed class AssistantTools
{
    public const int MaxItems = 6;
    private const int MaxPeriodDays = 120;

    private readonly EquipmentQueries _equipment;
    private readonly CatalogueAdminService _catalogue;
    private readonly List<string> _toolsUsed = [];

    public AssistantTools(EquipmentQueries equipment, CatalogueAdminService catalogue)
    {
        _equipment = equipment;
        _catalogue = catalogue;
    }

    public IReadOnlyList<string> ToolsUsed => _toolsUsed;

    /// <summary>Date range of the last search with dates, used to prefill the booking form.</summary>
    public DateOnly? RequestedFrom { get; private set; }

    public DateOnly? RequestedTo { get; private set; }

    /// <summary>Discards what a failed model attempt collected, before the next model of the chain starts.</summary>
    public void Reset()
    {
        _toolsUsed.Clear();
        RequestedFrom = null;
        RequestedTo = null;
    }

    public IList<AITool> Create() =>
    [
        AIFunctionFactory.Create(SearchCatalogueAsync, "search_catalogue", "Searches the equipment catalogue. Returns up to 6 items with their status; items without free dates are listed last."),
        AIFunctionFactory.Create(GetItemDetailsAsync, "get_item_details", "Returns the description, features, category rules (longest loan, usage guidelines) and status of one item."),
        AIFunctionFactory.Create(GetBookedPeriodsAsync, "get_booked_periods", "Returns the periods in which one item is taken (booked, overdue or in maintenance); a period without end date blocks every later day."),
        AIFunctionFactory.Create(ListCategoriesAsync, "list_categories", "Returns all equipment categories with the longest loan in days, whether they are specialised and their usage guidelines."),
    ];

    [Description("Searches the catalogue.")]
    public async Task<object> SearchCatalogueAsync(
        [Description("Keyword in English, because the catalogue is in English, such as camera, headset or projector; translate words of other languages; empty to list all items.")] string? keyword = null,
        [Description("Exact or partial category name, for example Cameras.")] string? category = null,
        [Description("First day the item must be free, YYYY-MM-DD. Give it together with availableTo.")] string? availableFrom = null,
        [Description("Last day the item must be free, YYYY-MM-DD, inclusive.")] string? availableTo = null,
        CancellationToken cancellationToken = default)
    {
        _toolsUsed.Add("search_catalogue");
        if (!TryParseRange(availableFrom, availableTo, out var from, out var to, out var rangeError))
        {
            return new { error = rangeError };
        }

        long? categoryId = null;
        if (!string.IsNullOrWhiteSpace(category))
        {
            var categories = await _catalogue.GetCategoriesAsync(cancellationToken);
            var match = categories.FirstOrDefault(item => item.Name.Contains(category.Trim(), StringComparison.OrdinalIgnoreCase));
            if (match is null)
            {
                return new { error = $"No category matches '{category}'.", categories = categories.Select(item => item.Name) };
            }

            categoryId = match.Id;
        }

        try
        {
            var page = await _equipment.SearchAsync(
                new EquipmentListQuery
                {
                    Q = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim(),
                    CategoryId = categoryId,
                    AvailableFrom = from,
                    AvailableTo = to,
                    PageSize = MaxItems,
                },
                cancellationToken);
            if (from is not null)
            {
                RequestedFrom = from;
                RequestedTo = to;
            }

            string? hint = null;
            if (page.TotalCount == 0)
            {
                var anyDates = from is null
                    ? page
                    : await _equipment.SearchAsync(new EquipmentListQuery { Q = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim(), CategoryId = categoryId, PageSize = 1 }, cancellationToken);
                hint = anyDates.TotalCount == 0
                    ? "The catalogue has no item that matches this search on any dates. Say that the catalogue does not have such an item."
                    : $"Matching items exist, but none is free for the whole range of {to!.Value.DayNumber - from!.Value.DayNumber + 1} days. Compare the range with the longest loan of the category from list_categories before you suggest other dates.";
            }

            return new
            {
                totalMatches = page.TotalCount,
                hint,
                items = page.Items.Select(item => new
                {
                    item.Id,
                    item.InventoryNumber,
                    item.Name,
                    category = item.CategoryName,
                    location = item.LocationName,
                    valueEur = item.Value,
                    item.Status,
                    item.Features,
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
            };
        }
        catch (NotFoundException)
        {
            return new { error = $"Item {itemId} does not exist." };
        }
    }

    [Description("Returns the taken periods of one item.")]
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
}
