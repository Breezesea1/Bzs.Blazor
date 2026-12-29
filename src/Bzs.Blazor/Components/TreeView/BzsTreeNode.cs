namespace Bzs.Blazor;

/// <summary>A stable destination or branch in a <see cref="BzsTreeView"/>.</summary>
/// <param name="Id">Stable unique id independent of the node instance.</param>
/// <param name="Label">Visible and accessible label.</param>
/// <param name="Children">Nested nodes. An empty collection defines a destination.</param>
/// <param name="Disabled">Whether the node and any descendants are unavailable for focus and activation.</param>
/// <param name="Icon">Optional decorative icon.</param>
public sealed record BzsTreeNode(
    string Id,
    string Label,
    IReadOnlyList<BzsTreeNode>? Children = null,
    bool Disabled = false,
    BzsIconData? Icon = null);
