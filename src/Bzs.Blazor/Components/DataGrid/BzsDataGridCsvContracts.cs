namespace Bzs.Blazor;

/// <summary>Chooses the row scope of a DataGrid CSV export.</summary>
public enum BzsDataGridCsvScope
{
    /// <summary>Exports the currently displayed page or virtual window.</summary>
    CurrentView,

    /// <summary>Exports every row in the displayed query's filtered and sorted result.</summary>
    FullQuery,
}

/// <summary>Streams the complete result of an accepted DataGrid query for CSV export.</summary>
public interface IBzsDataGridExportProvider<TItem>
{
    /// <summary>Gets rows in the same order as the displayed query, without page or window bounds.</summary>
    IAsyncEnumerable<TItem> GetExportRowsAsync(BzsDataGridRequest query, CancellationToken cancellationToken);
}
