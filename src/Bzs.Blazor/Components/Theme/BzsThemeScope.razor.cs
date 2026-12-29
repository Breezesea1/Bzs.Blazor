namespace Bzs.Blazor;

/// <summary>A partial theme that stays attached to changes outside its region.</summary>
public sealed partial class BzsThemeScope : BzsComponentBase
{
    private BzsThemeOverrides _overrides = new();

    /// <summary>Local scheme, or the parent's current scheme.</summary>
    [Parameter] public BzsThemeMode? Mode { get; set; }

    /// <summary>Local density, or inherited spacing.</summary>
    [Parameter] public BzsDensity? Density { get; set; }

    /// <summary>Local material, or the enclosing material.</summary>
    [Parameter] public BzsMaterial? Material { get; set; }

    /// <summary>Optional local quality.</summary>
    [Parameter] public BzsGlassQuality? GlassQuality { get; set; }

    /// <summary>Optional local motion preference.</summary>
    [Parameter] public BzsMotion? Motion { get; set; }

    /// <summary>Updates a subset of the inherited theme tokens.</summary>
    [Parameter] public Func<BzsTheme, BzsTheme>? Configure { get; set; }

    /// <summary>Explicit nonce for custom tokens when the provider supplies none.</summary>
    [Parameter] public string? CspNonce { get; set; }

    /// <summary>Content inside the region.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet() => _overrides = new()
    {
        Mode = Mode,
        Density = Density,
        Material = Material,
        GlassQuality = GlassQuality,
        Motion = Motion,
        Configure = Configure,
    };
}
