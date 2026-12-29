namespace Bzs.Blazor.Effects;

/// <summary>A Creative Effect that can be included in a DOM composition.</summary>
public enum BzsEffectKind
{
    /// <summary>A stationary glow at the boundary of the content.</summary>
    Halo,

    /// <summary>Fade the content into view.</summary>
    Fade,

    /// <summary>Move in along the inline axis.</summary>
    Slide,

    /// <summary>Change the content scale as it enters.</summary>
    Scale,

    /// <summary>Settle the content with a light rebound.</summary>
    Spring,

    /// <summary>Reveal descendants marked with <c>data-bzs-effect-item</c> in order.</summary>
    Stagger,

    /// <summary>Morph the decorative boundary into its resting corner radius.</summary>
    Morph,

    /// <summary>A light beam travelling around the boundary.</summary>
    TravelingBeam,

    /// <summary>A continuous luminous edge.</summary>
    LuminousEdge,

    /// <summary>A two-tone gradient stroke.</summary>
    GradientStroke,

    /// <summary>A boundary that pulses once.</summary>
    Pulse,

    /// <summary>A focused light at the top of the boundary.</summary>
    Spotlight,

    /// <summary>Pull the decorative boundary toward the pointer.</summary>
    Attraction,

    /// <summary>Leave brief traces as a pointer moves.</summary>
    Trail,

    /// <summary>Draw a ripple after a completed pointer press.</summary>
    Ripple,

    /// <summary>Move a pool of light with a mouse or pen.</summary>
    FollowingLight,

    /// <summary>Tilt the decorative plane toward the pointer.</summary>
    Tilt,
}

/// <summary>Configures one independently adjustable effect layer.</summary>
public sealed record BzsEffectLayer(BzsEffectKind Kind)
{
    /// <summary>Whether to render this layer.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Length of one pass in milliseconds. Zero skips timed motion.</summary>
    public int DurationMs { get; init; } = 320;

    /// <summary>Wait in milliseconds before this layer starts.</summary>
    public int DelayMs { get; init; }

    /// <summary>Visual intensity between zero and one.</summary>
    public double Strength { get; init; } = 1;

    /// <summary>Additional delay in milliseconds between staggered items.</summary>
    public int StaggerMs { get; init; } = 70;
}

/// <summary>Contains an ordered set of layers for a Creative Effect.</summary>
/// <param name="Layers">The layers to compose. Each active kind appears at most once.</param>
public sealed record BzsEffectPreset(IReadOnlyList<BzsEffectLayer> Layers)
{
    /// <summary>Combine a soft boundary with a short entrance.</summary>
    public static BzsEffectPreset HaloFade { get; } = new(
        Array.AsReadOnly(new BzsEffectLayer[] { new(BzsEffectKind.Halo), new(BzsEffectKind.Fade) }));
}
