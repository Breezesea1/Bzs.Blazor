using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Site.Client.Components;

/// <summary>The shared header and navigation for a dedicated component destination.</summary>
public sealed partial class DemoReferencePage
{
    [Inject]
    private DemoDestinationLinks Links { get; set; } = default!;

    [Parameter, EditorRequired]
    public DemoCatalogDestination Destination { get; set; } = default!;

    [Parameter, EditorRequired]
    public DemoCatalogDestination Group { get; set; } = default!;

    [Parameter, EditorRequired]
    public string ComponentName { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string Summary { get; set; } = string.Empty;

    [Parameter, EditorRequired]
    public string SourceUrl { get; set; } = string.Empty;

    [Parameter]
    public IReadOnlyList<DemoCatalogDestination> Related { get; set; } = [];

    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    private string Title => DemoCatalogChrome.GetName(Destination);

    private string TitleId => $"reference-{Destination.Id}-title";

    private string RelatedTitleId => $"reference-{Destination.Id}-related";
}
