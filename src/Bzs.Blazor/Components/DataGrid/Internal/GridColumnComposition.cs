using Microsoft.AspNetCore.Components.Rendering;

namespace Bzs.Blazor;

// A column can close over a variable from a Razor loop. Replaying that fragment
// during the grid's own corrective render creates fresh delegates indefinitely.
// Only an incoming parameter pass should compose the declarations again.
internal sealed class GridColumnComposition : ComponentBase
{
    private long _renderedRevision;

    [Parameter] public long Revision { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }

    protected override bool ShouldRender() => Revision != _renderedRevision;

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        _renderedRevision = Revision;
        builder.AddContent(0, ChildContent);
    }
}
