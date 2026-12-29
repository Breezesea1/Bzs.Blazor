namespace Bzs.Blazor.Effects;

/// <summary>A decorative treatment for a newly committed destination.</summary>
public enum BzsPageTransitionKind
{
    /// <summary>Dissolve the transition tint.</summary>
    Fade,
    /// <summary>Send a wave out from the middle of the destination.</summary>
    Ripple,
    /// <summary>Sweep a skewed lens across the destination.</summary>
    Distortion,
    /// <summary>Clear a coarse grid in stepped increments.</summary>
    Pixelation,
    /// <summary>Clear the destination through a changing geometric shape.</summary>
    Shape,
}
