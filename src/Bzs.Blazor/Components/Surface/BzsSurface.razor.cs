namespace Bzs.Blazor;

/// <summary>
/// Renders a semantic container with a token-driven depth treatment.
/// </summary>
public sealed partial class BzsSurface : BzsComponentBase
{
    /// <summary>
    /// Gets or sets the semantic depth treatment applied to the surface.
    /// </summary>
    [Parameter]
    public BzsSurfaceLevel Level { get; set; } = BzsSurfaceLevel.Flat;

    /// <summary>Material override for this surface and its content.</summary>
    [Parameter] public BzsMaterial? Material { get; set; }

    /// <summary>Local geometry in place of the level's default.</summary>
    [Parameter] public BzsShape? Shape { get; set; }

    /// <summary>
    /// Gets or sets the content rendered inside the surface.
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    private string LevelName => BzsSurfaceLevelNames.Name(Level);

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildAttributes($"bzs-surface bzs-surface--{LevelName}"),
                StringComparer.OrdinalIgnoreCase)
            {
                ["data-bzs-surface"] = LevelName,
            };

            if (Level is BzsSurfaceLevel.Raised or BzsSurfaceLevel.Elevated or BzsSurfaceLevel.Floating or BzsSurfaceLevel.Modal)
            {
                attributes["data-bzs-glass-layer"] = LevelName;
            }

            BzsAppearanceNames.Set(attributes, "material", Material);
            BzsAppearanceNames.Set(attributes, "shape", Shape);
            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (!Enum.IsDefined(Level))
        {
            throw new ArgumentOutOfRangeException(nameof(Level), Level, "The surface level is not supported.");
        }
    }
}
