using System.Globalization;
using System.Runtime.CompilerServices;

namespace Bzs.Blazor.Site.Client.Components;

internal sealed record GridFlowRow(int Id, string Item, decimal? Amount, string? Note)
{
    internal object? Value(string column) => column switch
    {
        "id" => Id,
        "item" => Item,
        "amount" => Amount,
        "note" => Note,
        _ => throw new ArgumentOutOfRangeException(nameof(column)),
    };
}

internal sealed class GridFlowProvider(IReadOnlyList<GridFlowRow> rows)
    : IBzsDataGridProvider<GridFlowRow>, IBzsDataGridRangeProvider<GridFlowRow>, IBzsDataGridExportProvider<GridFlowRow>
{
    internal int Requests { get; private set; }
    internal Action? RequestStarted { get; set; }
    internal bool FailNextWindow { get; set; }
    internal bool FailNextExport { get; set; }

    public async ValueTask<BzsDataGridResult<GridFlowRow>> GetItemsAsync(
        BzsDataGridRequest request, CancellationToken cancellationToken)
    {
        Requests++;
        RequestStarted?.Invoke();
        if (request.Window is not null)
        {
            var fail = FailNextWindow;
            FailNextWindow = false;
            await Task.Delay(120, cancellationToken);
            if (fail)
            {
                throw new IOException("Stock window is unavailable.");
            }
        }

        var filtered = GetQueryRows(request).ToArray();
        var start = request.Window?.StartIndex ?? (int)Math.Min(int.MaxValue, (request.Page - 1L) * request.PageSize);
        var count = request.Window?.Count ?? request.PageSize;
        return new(filtered.Skip(start).Take(count).ToArray(), filtered.Length);
    }

    public ValueTask<IReadOnlyList<GridFlowRow>> GetRangeAsync(
        BzsDataGridRangeRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var matches = GetQueryRows(request.Query).ToList();
        var anchor = matches.FindIndex(row => Equals(row.Id, request.AnchorKey));
        var target = matches.FindIndex(row => Equals(row.Id, request.TargetKey));
        if (anchor < 0 || target < 0)
        {
            throw new InvalidOperationException("Both range records must be present.");
        }
        return ValueTask.FromResult<IReadOnlyList<GridFlowRow>>(
            matches.GetRange(Math.Min(anchor, target), Math.Abs(anchor - target) + 1));
    }

    public async IAsyncEnumerable<GridFlowRow> GetExportRowsAsync(BzsDataGridRequest query,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var fail = FailNextExport;
        FailNextExport = false;
        foreach (var row in GetQueryRows(query))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return row;
            await Task.Yield();
            if (fail)
            {
                throw new IOException("Stock export is unavailable.");
            }
        }
    }

    private IEnumerable<GridFlowRow> GetQueryRows(BzsDataGridRequest query)
    {
        var filters = query.Filters.Count > 0 ? new BzsGridFilterGroup(BzsGridFilterJoin.All, query.Filters) : null;
        var matches = rows.Where(row => filters?.Matches(row.Value) != false
            && query.FilterGroup?.Matches(row.Value) != false
            && (query.SearchText is null || MatchesSearch(row, query.SearchText)));
        IOrderedEnumerable<GridFlowRow>? ordered = null;
        foreach (var sort in query.Sorts)
        {
            Func<GridFlowRow, object?> key = row => row.Value(sort.ColumnKey);
            ordered = (ordered, sort.Direction) switch
            {
                (null, BzsDataGridSortDirection.Ascending) => matches.OrderBy(key),
                (null, _) => matches.OrderByDescending(key),
                (_, BzsDataGridSortDirection.Ascending) => ordered.ThenBy(key),
                _ => ordered.ThenByDescending(key),
            };
        }
        return ordered ?? matches;
    }

    private static bool MatchesSearch(GridFlowRow row, string search) => new[]
    {
        row.Id.ToString(CultureInfo.CurrentCulture),
        row.Item,
        row.Amount?.ToString("N2", CultureInfo.CurrentCulture),
        row.Note,
    }.Any(value => value?.Contains(search, StringComparison.CurrentCultureIgnoreCase) == true);
}
