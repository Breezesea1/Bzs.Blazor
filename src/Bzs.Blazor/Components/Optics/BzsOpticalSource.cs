namespace Bzs.Blazor;

/// <summary>The explicit background sampled by an optical scene.</summary>
public sealed class BzsOpticalSource
{
    private BzsOpticalSource(string kind, string value, string? endColor = null) =>
        Descriptor = (kind, value, endColor);

    internal (string Kind, string Value, string? EndColor) Descriptor { get; }

    /// <summary>Uses an image URL that is readable by the browser's graphics renderer.</summary>
    public static BzsOpticalSource Image(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        return new("image", url);
    }

    /// <summary>Uses a linear gradient from the start color to the end color.</summary>
    public static BzsOpticalSource Gradient(string startColor, string endColor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(startColor);
        ArgumentException.ThrowIfNullOrWhiteSpace(endColor);
        return new("gradient", startColor, endColor);
    }

    /// <summary>Uses an HTML canvas that publishes a <c>bzs-optical-frame</c> event after drawing each frame.</summary>
    public static BzsOpticalSource Canvas(string elementId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(elementId);
        return new("canvas", elementId);
    }
}
