namespace Bzs.Blazor.Effects;

/// <summary>An optical treatment applied to a shared source canvas.</summary>
public enum BzsLensTreatment
{
    /// <summary>A rippled refraction with a rolling specular highlight.</summary>
    LiquidGlass,

    /// <summary>A convex lens that magnifies the background through its center.</summary>
    Lens,

    /// <summary>Disperses color channels around the edge of the lens.</summary>
    Dispersion,

    /// <summary>Reflects a mirrored view of the source at grazing angles.</summary>
    Reflection,

    /// <summary>A brushed metallic finish with a moving specular highlight.</summary>
    Metallic,
}
