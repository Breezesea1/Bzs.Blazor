namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    /// <summary>Gets or sets whether columns expose a pointer and keyboard move handle.</summary>
    [Parameter]
    public bool ReorderableColumns { get; set; }

    /// <summary>Proposes moving a visible column to the position of a peer with the same frozen placement.</summary>
    [JSInvokable]
    public Task ReportColumnMovedAsync(string columnKey, string targetColumnKey)
    {
        if (_disposed || !ReorderableColumns || !LayoutChanged.HasDelegate || columnKey == targetColumnKey)
        {
            return Task.CompletedTask;
        }

        var ordered = OrderedColumns;
        var visible = ordered.Where(IsColumnVisible).ToList();
        var from = visible.FindIndex(column => column.EffectiveKey == columnKey);
        var to = visible.FindIndex(column => column.EffectiveKey == targetColumnKey);
        if (from < 0 || to < 0)
        {
            return Task.CompletedTask;
        }

        var moved = visible[from];
        for (var index = Math.Min(from, to); index <= Math.Max(from, to); index++)
        {
            if (visible[index].EffectiveSticky != moved.EffectiveSticky)
            {
                return Task.CompletedTask;
            }
        }

        visible.RemoveAt(from);
        visible.Insert(to, moved);
        var next = 0;
        var keys = ordered.Select(column => IsColumnVisible(column) ? visible[next++].EffectiveKey : column.EffectiveKey)
            .ToArray();
        return LayoutChanged.InvokeAsync(new(Layout?.Columns, keys));
    }

    private string GetColumnMoveLabel(BzsDataGridColumn<TItem> column) =>
        GridLocalizer["MoveColumn", column.EffectiveAccessibleName!].Value;
}
