namespace EquipmentBooking.Application.Common.Paging;

/// <summary>One page of a list with the total number of matching items.</summary>
/// <param name="Items">Items of the requested page, in the order of the list.</param>
/// <param name="Page">Number of the returned page, starting at 1.</param>
/// <param name="PageSize">Maximum number of items per page.</param>
/// <param name="TotalCount">Number of matching items on all pages.</param>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    /// <summary>Number of pages; 0 when nothing matches.</summary>
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
