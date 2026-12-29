using System.Globalization;

namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private readonly HashSet<object?> _toggledGroups = [];
    private bool? _groupsInitiallyExpanded;
    private GridGroupKey? _focusedGroup;

    /// <summary>Gets or sets optional grouping over accepted rows. Grouping uses variable-height rows.</summary>
    [Parameter]
    public BzsDataGridGrouping<TItem>? Grouping { get; set; }

    private void SynchronizeGrouping()
    {
        if (Grouping is not null && Virtualization is not null)
        {
            throw new InvalidOperationException("DataGrid grouping requires variable-height rows.");
        }
        if (_groupsInitiallyExpanded != Grouping?.InitiallyExpanded)
        {
            _toggledGroups.Clear();
            _focusedGroup = null;
            _groupsInitiallyExpanded = Grouping?.InitiallyExpanded;
        }
    }

    private IEnumerable<GridBodyRow> GetBodyRows(IReadOnlyList<TItem> rows)
    {
        var entries = rows.Select((item, index) => new GridBodyRow(item, index));
        if (Grouping is not { } grouping)
        {
            foreach (var entry in entries)
            {
                foreach (var node in ExpandTreeRow(entry, rows.Count))
                {
                    yield return node;
                }
            }
            yield break;
        }

        var totals = FooterItems.ToLookup(grouping.KeySelector);
        foreach (var group in entries.GroupBy(entry => grouping.KeySelector(entry.Item)))
        {
            var contributors = totals[group.Key].ToArray();
            var label = grouping.LabelSelector?.Invoke(group.Key)
                ?? (group.Key is null ? GridLocalizer["GroupMissing"].Value : Convert.ToString(group.Key, CultureInfo.CurrentCulture));
            var expanded = grouping.InitiallyExpanded != _toggledGroups.Contains(group.Key);
            yield return new(default!, 0, new GridGroup(new(group.Key), label ?? string.Empty, contributors, expanded));
            if (expanded)
            {
                foreach (var entry in group)
                {
                    foreach (var node in ExpandTreeRow(entry, rows.Count))
                    {
                        yield return node;
                    }
                }
            }
        }
    }

    private void ToggleGroup(GridGroupKey key)
    {
        if (!_toggledGroups.Add(key.Value))
        {
            _toggledGroups.Remove(key.Value);
        }
        _focusedGroup = key;
    }

    private async ValueTask SynchronizeGroupFocusAsync()
    {
        if (_focusedGroup is not null)
        {
            _focusedGroup = null;
            await GetInterop().TryInvokeVoidAsync("focusGridGroup", _tableReference);
        }
    }

    private sealed record GridBodyRow(TItem Item, int Index, GridGroup? Group = null, TreeRow? Tree = null);
    private sealed record GridGroupKey(object? Value);
    private sealed record GridGroup(GridGroupKey Key, string Label, IReadOnlyList<TItem> Items, bool Expanded);
}
