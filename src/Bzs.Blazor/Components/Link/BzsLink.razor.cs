namespace Bzs.Blazor;

/// <summary>Renders a native hyperlink using the active theme's navigation color.</summary>
public sealed partial class BzsLink : BzsComponentBase
{
    /// <summary>The destination URL or fragment.</summary>
    [Parameter, EditorRequired] public string? Href { get; set; }

    /// <summary>The link's visible name and optional decorative content.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-link");

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (string.IsNullOrWhiteSpace(Href) || ChildContent is null)
        {
            throw new InvalidOperationException("BzsLink requires Href and ChildContent.");
        }
    }
}
