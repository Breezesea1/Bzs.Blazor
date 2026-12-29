namespace Bzs.Blazor.Effects;

/// <summary>The rendering budget for a Creative Effect.</summary>
public enum BzsEffectQuality
{
    /// <summary>Prefer lower rendering and simulation cost.</summary>
    Low,

    /// <summary>Balance detail and rendering cost.</summary>
    Medium,

    /// <summary>Prefer finer rendering and simulation detail.</summary>
    High,
}
