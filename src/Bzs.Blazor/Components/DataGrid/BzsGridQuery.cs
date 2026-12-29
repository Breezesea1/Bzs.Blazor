namespace Bzs.Blazor;

/// <summary>Describes the accepted search, filters, ordered sorts and paging of a DataGrid.</summary>
public sealed class BzsGridQuery
{
    /// <summary>Creates a query and snapshots its ordered sorts and AND-combined filters.</summary>
    public BzsGridQuery(
        int page = 1,
        int pageSize = 10,
        string? searchText = null,
        IReadOnlyList<BzsDataGridFilter>? filters = null,
        IReadOnlyList<BzsDataGridSort>? sorts = null,
        BzsGridFilterGroup? filterGroup = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(page);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
        Page = page;
        PageSize = pageSize;
        SearchText = string.IsNullOrWhiteSpace(searchText) ? null : searchText.Trim();
        Filters = BzsDataGridRequest.SnapshotFilters(filters);
        Sorts = BzsDataGridRequest.CreateSorts(null, sorts);
        FilterGroup = filterGroup;
    }

    /// <summary>Gets the requested one-based page.</summary>
    public int Page { get; }

    /// <summary>Gets the maximum number of rows on a page.</summary>
    public int PageSize { get; }

    /// <summary>Gets the trimmed search text, or null when search is inactive.</summary>
    public string? SearchText { get; }

    /// <summary>Gets the typed filters, with at most one filter per column.</summary>
    public IReadOnlyList<BzsDataGridFilter> Filters { get; }

    /// <summary>Gets the advanced conditions, AND-combined with search and column filters.</summary>
    public BzsGridFilterGroup? FilterGroup { get; }

    /// <summary>Gets the precedence-ordered sorts, with at most one sort per column.</summary>
    public IReadOnlyList<BzsDataGridSort> Sorts { get; }
}
