namespace Bzs.Blazor;

/// <summary>Partial appearance choices. Omitted values continue to track the enclosing scope.</summary>
public sealed record BzsThemeOverrides
{
    /// <summary>Requested colour mode for this region.</summary>
    public BzsThemeMode? Mode { get; init; }

    /// <summary>Preferred information density.</summary>
    public BzsDensity? Density { get; init; }

    /// <summary>Whether the region uses glass.</summary>
    public BzsMaterial? Material { get; init; }

    /// <summary>Quality retained even while glass is off.</summary>
    public BzsGlassQuality? GlassQuality { get; init; }

    /// <summary>Local interaction feedback.</summary>
    public BzsMotion? Motion { get; init; }

    /// <summary>Applies individual token changes to the current parent theme. Custom CSS requires a nonce.</summary>
    public Func<BzsTheme, BzsTheme>? Configure { get; init; }
}
