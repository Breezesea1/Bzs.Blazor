namespace Bzs.Blazor;

/// <summary>Optics for an entire theme, independent of the chosen palette.</summary>
public sealed record BzsGlassSettings
{
    /// <summary>Panel tint opacity in percent.</summary>
    public int Opacity { get; init; } = 72;

    /// <summary>Backdrop blur in CSS pixels.</summary>
    public int Blur { get; init; } = 18;

    /// <summary>Backdrop saturation in percent.</summary>
    public int Saturation { get; init; } = 135;

    /// <summary>Interaction Light strength in percent.</summary>
    public int Intensity { get; init; } = 65;

    /// <summary>Interaction Light falloff distance in CSS pixels.</summary>
    public int Radius { get; init; } = 60;

    /// <summary>Maximum refraction offset in CSS pixels.</summary>
    public int Refraction { get; init; } = 10;

    internal void Validate()
    {
        Check(Opacity, 0, 100, nameof(Opacity));
        Check(Blur, 0, 64, nameof(Blur));
        Check(Saturation, 0, 300, nameof(Saturation));
        Check(Intensity, 0, 100, nameof(Intensity));
        Check(Radius, 1, 512, nameof(Radius));
        Check(Refraction, 0, 64, nameof(Refraction));
    }

    private static void Check(int value, int minimum, int maximum, string name)
    {
        if (value < minimum || value > maximum)
        {
            throw new ArgumentOutOfRangeException(name, value, $"Expected {minimum} to {maximum}.");
        }
    }
}
