namespace Bzs.Blazor;

/// <summary>Gives media a responsive area with a preferred width-to-height ratio.</summary>
public sealed partial class BzsAspectRatio : BzsComponentBase
{
    /// <summary>Preferred built-in ratio. Use the --bzs-aspect-ratio CSS property for other ratios.</summary>
    [Parameter] public BzsAspect Ratio { get; set; } = BzsAspect.Widescreen;

    /// <summary>Media or other content arranged within the area.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes($"bzs-aspect-ratio {RatioClass}");

    private string RatioClass => Ratio switch
    {
        BzsAspect.Square => "bzs-aspect-ratio--square",
        BzsAspect.Standard => "bzs-aspect-ratio--standard",
        BzsAspect.Photo => "bzs-aspect-ratio--photo",
        BzsAspect.Widescreen => "bzs-aspect-ratio--widescreen",
        BzsAspect.Portrait => "bzs-aspect-ratio--portrait",
        _ => throw new ArgumentOutOfRangeException(nameof(Ratio), Ratio, "Unsupported aspect ratio."),
    };
}

/// <summary>Common media width-to-height ratios.</summary>
public enum BzsAspect
{
    /// <summary>1:1.</summary>
    Square,
    /// <summary>4:3.</summary>
    Standard,
    /// <summary>3:2.</summary>
    Photo,
    /// <summary>16:9.</summary>
    Widescreen,
    /// <summary>9:16.</summary>
    Portrait,
}
