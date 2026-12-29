namespace Bzs.Blazor.Effects;

/// <summary>The built-in background displayed by a shader surface.</summary>
public enum BzsShaderBackground
{
    /// <summary>A slowly shifting color gradient.</summary>
    Gradient,

    /// <summary>Drifting bands of atmospheric light.</summary>
    Aurora,

    /// <summary>Moving diagonal shafts of light.</summary>
    Beams,

    /// <summary>Layered, undulating wavefronts.</summary>
    Waves,

    /// <summary>A receding grid with moving intersections.</summary>
    Grid,

    /// <summary>A drifting field of coherent noise.</summary>
    Noise,

    /// <summary>A fluid field disturbed by local mouse, pen, and touch input.</summary>
    Fluid,
}
