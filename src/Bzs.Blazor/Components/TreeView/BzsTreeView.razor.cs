using Bzs.Blazor.Components.Structure;

namespace Bzs.Blazor;

/// <summary>Displays a hierarchy with controlled branch expansion and current destination.</summary>
public sealed partial class BzsTreeView : BzsComponentBase, IAsyncDisposable
{
    private IReadOnlyList<TreeEntry> _roots = [];
    private Dictionary<string, TreeEntry> _entries = new(StringComparer.Ordinal);
    private HashSet<string> _currentPath = new(StringComparer.Ordinal);
    private string? _focusedId;
    private ElementReference _tree;
    private BzsJsModule? _keyboard;
    private bool _attached;
    private bool _disposed;

    /// <summary>Root nodes. Ids must be unique throughout the hierarchy.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsTreeNode> Nodes { get; set; } = [];

    /// <summary>Id of the accepted destination, including a destination in a closed branch.</summary>
    [Parameter] public string? CurrentId { get; set; }

    /// <summary>Requests navigation to an available leaf. The consumer accepts by supplying its id.</summary>
    [Parameter] public EventCallback<string> CurrentIdChanged { get; set; }

    /// <summary>Ids of the branches the caller has opened.</summary>
    [Parameter] public IReadOnlyCollection<string> ExpandedIds { get; set; } = [];

    /// <summary>Requests a replacement set of expanded ids.</summary>
    [Parameter] public EventCallback<IReadOnlyCollection<string>> ExpandedIdsChanged { get; set; }

    /// <summary>Names the tree for assistive technology.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Optional visual label template. The node label remains its accessible name.</summary>
    [Parameter] public RenderFragment<BzsTreeNode>? NodeTemplate { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildAttributes("bzs-tree"), StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = "tree",
            };
            if (!string.IsNullOrWhiteSpace(AccessibleName))
            {
                attributes["aria-label"] = AccessibleName.Trim();
            }
            else
            {
                attributes.TryAdd("aria-label", BzsStructureResources.Get("Tree"));
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Nodes);
        ArgumentNullException.ThrowIfNull(ExpandedIds);

        var previousFocus = Find(_focusedId);
        _entries = new(StringComparer.Ordinal);
        _roots = ReadNodes(Nodes, null, true, ExpandedIds.ToHashSet(StringComparer.Ordinal));

        var current = Find(CurrentId);
        _currentPath = new(StringComparer.Ordinal);
        for (var ancestor = current?.Parent; ancestor is not null; ancestor = ancestor.Parent)
        {
            _currentPath.Add(ancestor.Node.Id);
        }

        var focus = Find(_focusedId);
        while (focus is not null && !CanFocus(focus))
        {
            focus = focus.Parent;
        }

        for (var ancestor = previousFocus?.Parent; focus is null && ancestor is not null; ancestor = ancestor.Parent)
        {
            var replacement = Find(ancestor.Node.Id);
            if (replacement is not null && CanFocus(replacement))
            {
                focus = replacement;
            }
        }

        _focusedId = focus?.Node.Id
            ?? (current is not null && CanFocus(current) ? current.Node.Id : _entries.Values.FirstOrDefault(CanFocus)?.Node.Id);
    }

    private IReadOnlyList<TreeEntry> ReadNodes(
        IReadOnlyList<BzsTreeNode> nodes, TreeEntry? parent, bool visible, HashSet<string> expanded)
    {
        var entries = new List<TreeEntry>(nodes.Count);
        foreach (var node in nodes)
        {
            ArgumentNullException.ThrowIfNull(node);
            ArgumentException.ThrowIfNullOrWhiteSpace(node.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(node.Label);

            var children = node.Children ?? [];
            var entry = new TreeEntry(node, parent, visible, children.Count > 0 && expanded.Contains(node.Id));
            if (!_entries.TryAdd(node.Id, entry))
            {
                throw new ArgumentException($"Tree node ids must be unique. Duplicate id '{node.Id}'.", nameof(Nodes));
            }

            entries.Add(entry);
            if (children.Count > 0)
            {
                entry.Children = ReadNodes(children, entry, visible && entry.Expanded, expanded);
            }
        }

        return entries;
    }

    private TreeEntry? Find(string? id) => id is not null && _entries.TryGetValue(id, out var entry) ? entry : null;

    private static bool CanFocus(TreeEntry entry) => entry.Visible && !entry.Disabled;

    private static string Aria(bool value) => value ? "true" : "false";

    private void HandleFocus(TreeEntry entry)
    {
        if (CanFocus(entry))
        {
            _focusedId = entry.Node.Id;
        }
    }

    private Task ActivateAsync(TreeEntry entry)
    {
        if (!CanFocus(entry))
        {
            return Task.CompletedTask;
        }

        _focusedId = entry.Node.Id;
        if (entry.Children.Count == 0)
        {
            return CurrentIdChanged.InvokeAsync(entry.Node.Id);
        }

        var next = ExpandedIds.ToHashSet(StringComparer.Ordinal);
        if (!next.Remove(entry.Node.Id))
        {
            next.Add(entry.Node.Id);
        }

        return ExpandedIdsChanged.InvokeAsync(next.ToArray());
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _attached)
        {
            return;
        }

        _keyboard ??= new BzsJsModule(JS, "./_content/Bzs.Blazor/Components/TreeView/BzsTreeView.razor.js",
            options: new(TreatObjectDisposedAsTransient: true));
        _attached = await _keyboard.TryInvokeVoidAsync("attach", _tree);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _disposed = true;
        if (_keyboard is null)
        {
            return;
        }

        try
        {
            if (_keyboard.IsLoaded)
            {
                await _keyboard.TryInvokeVoidAsync("detach", _tree);
            }
        }
        finally
        {
            await _keyboard.DisposeAsync();
        }
    }

    private sealed class TreeEntry(BzsTreeNode node, TreeEntry? parent, bool visible, bool expanded)
    {
        internal BzsTreeNode Node { get; } = node;
        internal TreeEntry? Parent { get; } = parent;
        internal bool Visible { get; } = visible;
        internal bool Expanded { get; } = expanded;
        internal bool Disabled { get; } = node.Disabled || parent?.Disabled == true;
        internal IReadOnlyList<TreeEntry> Children { get; set; } = [];
    }
}
