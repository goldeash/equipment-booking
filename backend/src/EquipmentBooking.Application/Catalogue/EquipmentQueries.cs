using EquipmentBooking.Application.Common.Abstractions;
using EquipmentBooking.Application.Common.Errors;
using EquipmentBooking.Application.Common.Paging;
using EquipmentBooking.Application.Common.Time;
using EquipmentBooking.Application.Common.Validation;
using EquipmentBooking.Domain.Bookings;
using EquipmentBooking.Domain.Catalogue;
using EquipmentBooking.Domain.Users;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace EquipmentBooking.Application.Catalogue;

/// <summary>Catalogue search, item card, booked periods and item history (US-03, US-04, US-32).</summary>
public sealed class EquipmentQueries
{
    private readonly IAppDbContext _db;
    private readonly IEquipmentTextSearch _textSearch;
    private readonly OrganisationCalendar _calendar;
    private readonly ICurrentUser _currentUser;
    private readonly IValidator<EquipmentListQuery> _listValidator;
    private readonly IValidator<BookedPeriodsQuery> _periodsValidator;

    public EquipmentQueries(
        IAppDbContext db,
        IEquipmentTextSearch textSearch,
        OrganisationCalendar calendar,
        ICurrentUser currentUser,
        IValidator<EquipmentListQuery> listValidator,
        IValidator<BookedPeriodsQuery> periodsValidator)
    {
        _db = db;
        _textSearch = textSearch;
        _calendar = calendar;
        _currentUser = currentUser;
        _listValidator = listValidator;
        _periodsValidator = periodsValidator;
    }

    public async Task<PagedResult<EquipmentListItem>> SearchAsync(EquipmentListQuery query, CancellationToken cancellationToken)
    {
        await _listValidator.EnsureValidAsync(query, cancellationToken);
        var today = await _calendar.GetTodayAsync(cancellationToken);
        var items = _db.EquipmentItems.AsNoTracking();

        if (!(query.IncludeRetired && _currentUser.IsInRole(RoleCodes.Administrator)))
        {
            items = items.Where(item => item.RetiredAt == null);
        }

        if (!string.IsNullOrWhiteSpace(query.Q))
        {
            var term = query.Q.Trim();
            items = _textSearch.Apply(items, term);
        }

        if (query.CategoryId is { } categoryId)
        {
            items = items.Where(item => item.CategoryId == categoryId);
        }

        if (query.LocationId is { } locationId)
        {
            items = items.Where(item => item.LocationId == locationId);
        }

        foreach (var featureId in query.FeatureIds ?? [])
        {
            items = items.Where(item => item.Features.Any(feature => feature.Id == featureId));
        }

        if (query.AvailableFrom is { } from && query.AvailableTo is { } to)
        {
            items = items.Where(item =>
                item.RetiredAt == null
                && !_db.Bookings.Any(booking =>
                    booking.EquipmentItemId == item.Id
                    && BookingStatusCodes.Blocking.Contains(booking.StatusCode)
                    && booking.StartDate <= to
                    && booking.EndDate >= from)
                && !_db.Bookings.Any(booking =>
                    booking.EquipmentItemId == item.Id
                    && booking.StatusCode == BookingStatusCodes.Overdue)
                && !_db.MaintenanceRecords.Any(record =>
                    record.EquipmentItemId == item.Id
                    && record.TakesOutOfService
                    && record.StartDate <= to
                    && (record.EndDate == null || record.EndDate >= from)));
        }

        var rows = WithAvailability(items, today);

        // Items without a free day go last in every order: they cannot be booked.
        var ordered = rows.OrderBy(row => row.Item.RetiredAt == null && !row.HasFreeDay);
        rows = query.Sort switch
        {
            "-name" => ordered.ThenByDescending(row => row.Item.Name).ThenBy(row => row.Item.Id),
            "inventoryNumber" => ordered.ThenBy(row => row.Item.InventoryNumber),
            "-inventoryNumber" => ordered.ThenByDescending(row => row.Item.InventoryNumber),
            "value" => ordered.ThenBy(row => row.Item.Value).ThenBy(row => row.Item.Id),
            "-value" => ordered.ThenByDescending(row => row.Item.Value).ThenBy(row => row.Item.Id),
            _ => ordered.ThenBy(row => row.Item.Name).ThenBy(row => row.Item.Id),
        };

        return await rows
            .Select(row => new EquipmentListItem(
                row.Item.Id,
                row.Item.InventoryNumber,
                row.Item.Name,
                row.Item.CategoryId,
                row.Item.Category!.Name,
                row.Item.LocationId,
                row.Item.Location!.Name,
                row.Item.Value,
                row.Item.ConditionCode,
                row.Item.RetiredAt != null
                    ? ItemStatusCodes.Retired
                    : row.OutOfService
                        ? ItemStatusCodes.OutOfService
                        : row.HasFreeDay ? ItemStatusCodes.Available : ItemStatusCodes.NoFreeDates,
                row.Item.IsSpecialised || row.Item.Category.IsSpecialised,
                row.Item.Features.OrderBy(feature => feature.Name).Select(feature => feature.Name).ToList()))
            .ToPagedResultAsync(query, cancellationToken);
    }

    public async Task<EquipmentDetails> GetAsync(long id, CancellationToken cancellationToken)
    {
        var today = await _calendar.GetTodayAsync(cancellationToken);
        var details = await WithAvailability(_db.EquipmentItems.AsNoTracking().Where(item => item.Id == id), today)
            .Select(row => new EquipmentDetails(
                row.Item.Id,
                row.Item.InventoryNumber,
                row.Item.Name,
                row.Item.Description,
                new CategorySummary(
                    row.Item.CategoryId,
                    row.Item.Category!.Name,
                    row.Item.Category.MaxLoanDays,
                    row.Item.Category.UsageGuidelines,
                    row.Item.Category.IsSpecialised),
                new NamedItem(row.Item.LocationId, row.Item.Location!.Name),
                row.Item.Value,
                row.Item.ConditionCode,
                row.Item.RetiredAt != null
                    ? ItemStatusCodes.Retired
                    : row.OutOfService
                        ? ItemStatusCodes.OutOfService
                        : row.HasFreeDay ? ItemStatusCodes.Available : ItemStatusCodes.NoFreeDates,
                row.Item.IsSpecialised,
                row.Item.Features.OrderBy(feature => feature.Name).Select(feature => new NamedItem(feature.Id, feature.Name)).ToList(),
                row.Item.RetiredAt))
            .SingleOrDefaultAsync(cancellationToken);

        if (details is null || (details.Status == ItemStatusCodes.Retired && !_currentUser.IsInRole(RoleCodes.Administrator)))
        {
            throw new NotFoundException("Equipment item", id);
        }

        return details;
    }

    public async Task<IReadOnlyList<BookedPeriod>> GetBookedPeriodsAsync(long id, BookedPeriodsQuery query, CancellationToken cancellationToken)
    {
        await _periodsValidator.EnsureValidAsync(query, cancellationToken);
        if (!await _db.EquipmentItems.AnyAsync(item => item.Id == id, cancellationToken))
        {
            throw new NotFoundException("Equipment item", id);
        }

        var periods = await LoadBookedPeriodsAsync([id], query, cancellationToken);
        return periods[id];
    }

    /// <summary>Booked periods of several items at once, with the same rules as for one item; items without periods get an empty list.</summary>
    public async Task<IReadOnlyDictionary<long, IReadOnlyList<BookedPeriod>>> GetBookedPeriodsAsync(
        IReadOnlyCollection<long> ids,
        BookedPeriodsQuery query,
        CancellationToken cancellationToken)
    {
        await _periodsValidator.EnsureValidAsync(query, cancellationToken);
        return await LoadBookedPeriodsAsync(ids, query, cancellationToken);
    }

    private async Task<IReadOnlyDictionary<long, IReadOnlyList<BookedPeriod>>> LoadBookedPeriodsAsync(
        IReadOnlyCollection<long> ids,
        BookedPeriodsQuery query,
        CancellationToken cancellationToken)
    {
        var bookings = await _db.Bookings.AsNoTracking()
            .Where(booking =>
                ids.Contains(booking.EquipmentItemId)
                && BookingStatusCodes.Blocking.Contains(booking.StatusCode)
                && booking.StartDate <= query.To
                && (booking.EndDate >= query.From || booking.StatusCode == BookingStatusCodes.Overdue))
            .Select(booking => new
            {
                booking.EquipmentItemId,
                Period = booking.StatusCode == BookingStatusCodes.Overdue
                    ? new BookedPeriod(booking.StartDate, null, BookedPeriod.OverdueKind)
                    : new BookedPeriod(booking.StartDate, booking.EndDate, BookedPeriod.BookingKind),
            })
            .ToListAsync(cancellationToken);
        var maintenance = await _db.MaintenanceRecords.AsNoTracking()
            .Where(record =>
                ids.Contains(record.EquipmentItemId)
                && record.TakesOutOfService
                && record.StartDate <= query.To
                && (record.EndDate == null || record.EndDate >= query.From))
            .Select(record => new
            {
                record.EquipmentItemId,
                Period = new BookedPeriod(record.StartDate, record.EndDate, BookedPeriod.MaintenanceKind),
            })
            .ToListAsync(cancellationToken);

        var all = bookings.Concat(maintenance).ToLookup(row => row.EquipmentItemId, row => row.Period);
        return ids.Distinct().ToDictionary(
            id => id,
            id => (IReadOnlyList<BookedPeriod>)[.. all[id].OrderBy(period => period.StartDate)]);
    }

    /// <summary>
    /// Adds the availability facts of every item, evaluated by the database within the same query. An
    /// item has a free day when today, or the day after the end of one of its bookings or maintenance
    /// periods, lies before the availability horizon and is taken by no blocking booking, overdue loan
    /// (blocks every later day) or out of service maintenance; the first free day is always one of these.
    /// </summary>
    private IQueryable<ItemAvailabilityRow> WithAvailability(IQueryable<EquipmentItem> items, DateOnly today)
    {
        var horizon = today.AddDays(ItemStatusCodes.AvailabilityHorizonDays);
        var bookings = _db.Bookings.Where(booking => BookingStatusCodes.Blocking.Contains(booking.StatusCode));
        var maintenance = _db.MaintenanceRecords.Where(record => record.TakesOutOfService);

        return items.Select(item => new ItemAvailabilityRow
        {
            Item = item,
            OutOfService = maintenance.Any(record =>
                record.EquipmentItemId == item.Id
                && record.StartDate <= today
                && (record.EndDate == null || record.EndDate >= today)),
            HasFreeDay = bookings
                .Where(booking =>
                    booking.EquipmentItemId == item.Id
                    && booking.StatusCode != BookingStatusCodes.Overdue
                    && booking.EndDate >= today
                    && booking.EndDate < horizon)
                .Select(booking => booking.EndDate.AddDays(1))
                .Concat(maintenance
                    .Where(record =>
                        record.EquipmentItemId == item.Id
                        && record.EndDate != null
                        && record.EndDate >= today
                        && record.EndDate < horizon)
                    .Select(record => record.EndDate!.Value.AddDays(1)))
                .Concat(new[] { today })
                .Any(day =>
                    !bookings.Any(booking =>
                        booking.EquipmentItemId == item.Id
                        && booking.StartDate <= day
                        && (booking.EndDate >= day || booking.StatusCode == BookingStatusCodes.Overdue))
                    && !maintenance.Any(record =>
                        record.EquipmentItemId == item.Id
                        && record.StartDate <= day
                        && (record.EndDate == null || record.EndDate >= day))),
        });
    }

    public async Task<IReadOnlyList<EquipmentHistoryEvent>> GetHistoryAsync(long id, CancellationToken cancellationToken)
    {
        if (!await _db.EquipmentItems.AnyAsync(item => item.Id == id, cancellationToken))
        {
            throw new NotFoundException("Equipment item", id);
        }

        var loans = await _db.Bookings.AsNoTracking()
            .Where(booking => booking.EquipmentItemId == id && booking.Loan != null)
            .Select(booking => new
            {
                booking.Id,
                booking.StartDate,
                booking.EndDate,
                RequesterName = _db.Users.Where(user => user.Id == booking.RequesterId).Select(user => user.FullName).FirstOrDefault(),
                booking.AnonymousRef,
                booking.Loan!.IssuedAt,
                booking.Loan.ReturnedAt,
                booking.Loan.ReturnConditionCode,
            })
            .ToListAsync(cancellationToken);
        var maintenance = await _db.MaintenanceRecords.AsNoTracking()
            .Where(record => record.EquipmentItemId == id)
            .Select(record => new { record.CreatedAt, record.MaintenanceTypeCode, record.StartDate, record.EndDate, record.Description })
            .ToListAsync(cancellationToken);
        var conditions = await _db.EquipmentConditionChanges.AsNoTracking()
            .Where(change => change.EquipmentItemId == id)
            .Select(change => new { change.ChangedAt, change.FromConditionCode, change.ToConditionCode })
            .ToListAsync(cancellationToken);

        var events = new List<EquipmentHistoryEvent>();
        foreach (var loan in loans)
        {
            var holder = loan.RequesterName ?? $"anonymised ({loan.AnonymousRef})";
            events.Add(new EquipmentHistoryEvent(loan.IssuedAt, "issued", $"Issued to {holder} for {loan.StartDate:yyyy-MM-dd} to {loan.EndDate:yyyy-MM-dd}", loan.Id));
            if (loan.ReturnedAt is { } returnedAt)
            {
                events.Add(new EquipmentHistoryEvent(returnedAt, "returned", $"Returned by {holder} in condition {loan.ReturnConditionCode}", loan.Id));
            }
        }

        events.AddRange(maintenance.Select(record => new EquipmentHistoryEvent(
            record.CreatedAt,
            "maintenance",
            $"{record.MaintenanceTypeCode} from {record.StartDate:yyyy-MM-dd}{(record.EndDate is { } end ? $" to {end:yyyy-MM-dd}" : string.Empty)}: {record.Description}",
            null)));
        events.AddRange(conditions.Select(change => new EquipmentHistoryEvent(
            change.ChangedAt,
            "condition",
            change.FromConditionCode is null ? $"Condition set to {change.ToConditionCode}" : $"Condition changed from {change.FromConditionCode} to {change.ToConditionCode}",
            null)));

        return [.. events.OrderByDescending(item => item.OccurredAt)];
    }

}
