namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private HashSet<object?>? _expandedTreeKeys;
    private bool _treeInterop;

    /// <summary>Gets or sets a typed selector for the ordered children of each record. Requires ItemKey.</summary>
    [Parameter]
    public Func<TItem, IReadOnlyList<TItem>?>? TreeChildren { get; set; }

    /// <summary>Gets or sets the accepted keys of branches whose children are shown.</summary>
    [Parameter]
    public IReadOnlyList<object?> ExpandedTreeItemKeys { get; set; } = [];

    /// <summary>Gets or sets the callback that proposes a new set of expanded branch keys.</summary>
    [Parameter]
    public EventCallback<IReadOnlyList<object?>> ExpandedTreeItemKeysChanged { get; set; }

    private string TreeInstructionsId => $"{_instanceId}-tree-keys";
    private bool InteractiveTree => TreeChildren is not null && RendererInfo.IsInteractive;

    private void SynchronizeTreeParameters()
    {
        ArgumentNullException.ThrowIfNull(ExpandedTreeItemKeys);
        if (TreeChildren is not null && (ItemKey is null || Virtualization is not null))
        {
            throw new InvalidOperationException("A tree DataGrid requires ItemKey and variable-height rows.");
        }
        _expandedTreeKeys = TreeChildren is null ? null : new(ExpandedTreeItemKeys, KeyComparer);
    }

    private bool IsTreeExpanded(TItem item) => _expandedTreeKeys?.Contains(GetItemKey(item)) == true;

    private IEnumerable<TItem> EnumerateTreeItems(IReadOnlyList<TItem> items, bool onlyExpanded = false)
    {
        foreach (var item in items)
        {
            yield return item;
            if ((!onlyExpanded || IsTreeExpanded(item)) && TreeChildren?.Invoke(item) is { Count: > 0 } children)
            {
                foreach (var child in EnumerateTreeItems(children, onlyExpanded))
                {
                    yield return child;
                }
            }
        }
    }

    private IReadOnlyList<TItem> PageSelectionRows(IReadOnlyList<TItem> rows) => TreeChildren is null
        ? rows : EnumerateTreeItems(rows, onlyExpanded: true).ToArray();

    private IEnumerable<GridBodyRow> ExpandTreeRow(GridBodyRow entry, int siblingCount, TreeRow? parent = null, int childIndex = 0)
    {
        if (TreeChildren is null)
        {
            yield return entry;
            yield break;
        }

        var level = (parent?.Level ?? 0) + 1;
        var position = parent is null ? entry.Index + 1 : childIndex + 1;
        var rowId = $"{parent?.Id ?? $"{_instanceId}-tree"}-{position}";
        var children = TreeChildren(entry.Item);
        var tree = new TreeRow(rowId, parent?.Id, level, position, siblingCount,
            children is { Count: > 0 } ? IsTreeExpanded(entry.Item) : null);
        yield return entry with { Tree = tree };
        if (tree.Expanded == true)
        {
            for (var index = 0; index < children!.Count; index++)
            {
                foreach (var node in ExpandTreeRow(new GridBodyRow(children[index], entry.Index), children.Count, tree, index))
                {
                    yield return node;
                }
            }
        }
    }

    private Task ToggleTreeBranchAsync(TItem item)
    {
        var key = GetItemKey(item);
        var keys = IsTreeExpanded(item) ? ExpandedTreeItemKeys.Where(existing => !KeyComparer.Equals(existing, key))
            : ExpandedTreeItemKeys.Append(key);
        return ExpandedTreeItemKeysChanged.InvokeAsync(Array.AsReadOnly(keys.ToArray()));
    }

    private string GetTreeRecordName(TItem item) => Normalize(RowAccessibleName?.Invoke(item))
        ?? GridLocalizer["TreeRecord", GetItemKey(item)].Value;

    private async ValueTask SynchronizeTreeKeyboardAsync()
    {
        if (InteractiveTree)
        {
            _treeInterop = true;
            await GetInterop().TryInvokeVoidAsync("applyTreeKeyboard", _tableReference);
        }
        else if (_treeInterop)
        {
            _treeInterop = false;
            await GetInterop().TryInvokeVoidAsync("disposeTreeKeyboard", _tableReference);
        }
    }

    private sealed record TreeRow(string Id, string? ParentId, int Level, int Position, int Count, bool? Expanded);
}
