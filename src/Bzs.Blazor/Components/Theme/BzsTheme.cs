namespace Bzs.Blazor;

/// <summary>
/// Selects the requested built-in color scheme.
/// </summary>
public enum BzsThemeMode
{
    /// <summary>Uses the built-in light scheme.</summary>
    Light,

    /// <summary>Uses the built-in dark scheme.</summary>
    Dark,

    /// <summary>Follows the browser color-scheme preference after interactivity begins.</summary>
    System,
}

/// <summary>
/// Selects the control density applied through semantic CSS variables.
/// </summary>
public enum BzsDensity
{
    /// <summary>Uses compact, productivity-oriented dimensions.</summary>
    Compact,

    /// <summary>Uses more spacious dimensions for lower-density interfaces.</summary>
    Comfortable,

    /// <summary>Uses the primary pointer, with compact spacing before input capabilities are known.</summary>
    Auto,
}

/// <summary>
/// Identifies the semantic elevation treatment of a component surface.
/// </summary>
public enum BzsSurfaceLevel
{
    /// <summary>A flat base surface.</summary>
    Flat,

    /// <summary>A subtly raised surface.</summary>
    Raised,

    /// <summary>An inset surface.</summary>
    Inset,

    /// <summary>A card or toolbar above the content plane.</summary>
    Elevated,

    /// <summary>A floating menu or option panel.</summary>
    Floating,

    /// <summary>A dialog or drawer over a scrim.</summary>
    Modal,
}

/// <summary>
/// Defines semantic color values for one color scheme.
/// </summary>
public sealed record BzsThemeColors(
    string Canvas,
    string Surface,
    string SurfaceRaised,
    string SurfaceInset,
    string SurfaceOverlay,
    string Text,
    string TextMuted,
    string Border,
    string BorderSubtle,
    string FocusRing,
    string Primary,
    string OnPrimary,
    string Success,
    string Warning,
    string Error,
    string Info,
    string DisabledSurface,
    string DisabledText,
    string Scrim,
    BzsStatusColors SuccessColors,
    BzsStatusColors WarningColors,
    BzsStatusColors ErrorColors,
    BzsStatusColors InfoColors);

/// <summary>Independent foreground, surface, boundary and interaction colours for one meaning.</summary>
public sealed record BzsStatusColors(string Text, string Fill, string Edge, string Hover);

/// <summary>
/// Defines semantic shadows and focus depth tokens.
/// </summary>
public sealed record BzsThemeDepth(
    string RaisedShadow,
    string InsetShadow,
    string ElevatedShadow,
    string FloatingShadow,
    string ModalShadow,
    string FocusShadow);

/// <summary>
/// Defines semantic dimensions for control and surface shape.
/// </summary>
public sealed record BzsThemeShape(
    string ControlRadius,
    string ContainerRadius,
    string SmallRadius,
    string FloatingRadius,
    string ModalRadius,
    string BorderWidth);

/// <summary>
/// Defines the semantic typography values shared by a theme.
/// </summary>
public sealed record BzsThemeTypography(
    string FontFamily,
    string FontSize,
    string SmallFontSize,
    string LineHeight,
    string FontWeightRegular,
    string FontWeightMedium,
    string FontWeightSemibold,
    string FontWeightBold);

/// <summary>
/// Defines semantic motion values shared by a theme.
/// </summary>
public sealed record BzsThemeMotion(
    string FastDuration,
    string NormalDuration,
    string SlowDuration,
    string Easing);

/// <summary>
/// Defines immutable semantic tokens for both light and dark color schemes.
/// </summary>
public sealed record BzsTheme(
    BzsThemeColors LightColors,
    BzsThemeColors DarkColors,
    BzsThemeDepth LightDepth,
    BzsThemeDepth DarkDepth,
    BzsThemeShape Shape,
    BzsThemeTypography Typography,
    BzsThemeMotion Motion)
{
    /// <summary>Glass settings shared by the two colour schemes.</summary>
    public BzsGlassSettings Glass { get; init; } = new();

    /// <summary>Base spacing in CSS pixels at the default text size, from 2 to 8.</summary>
    public int SpacingUnit { get; init; } = 4;

    /// <summary>
    /// Exports both schemes and accessibility rules for a single CSS class.
    /// Load the result after bzs.blazor.css and apply the class to a theme provider.
    /// The exported theme follows inheriting scopes that change the theme mode.
    /// </summary>
    public string ToStyleSheet(string className)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(className);
        if (!char.IsAsciiLetter(className[0]) || className.Any(static c => !char.IsAsciiLetterOrDigit(c) && c is not '-' and not '_'))
        {
            throw new ArgumentException("Use a class name starting with a letter followed by letters, digits, dashes or underscores.", nameof(className));
        }

        return BzsThemeCssBuilder.BuildForSelector("." + className, this);
    }

    /// <summary>
    /// Gets the color values for an effective light or dark mode.
    /// </summary>
    /// <param name="mode">The resolved theme mode.</param>
    /// <returns>The matching semantic color values.</returns>
    public BzsThemeColors GetColors(BzsThemeMode mode) => mode switch
    {
        BzsThemeMode.Dark => DarkColors,
        BzsThemeMode.Light or BzsThemeMode.System => LightColors,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "The theme mode is not supported."),
    };

    /// <summary>Gets the depth values for an effective light or dark mode.</summary>
    public BzsThemeDepth GetDepth(BzsThemeMode mode) => mode switch
    {
        BzsThemeMode.Dark => DarkDepth,
        BzsThemeMode.Light or BzsThemeMode.System => LightDepth,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "The theme mode is not supported."),
    };
}

/// <summary>
/// Provides the immutable built-in theme values used by the external stylesheet.
/// </summary>
public static class BzsThemes
{
    /// <summary>
    /// Gets the independently designed built-in light color scheme.
    /// </summary>
    public static BzsThemeColors Light { get; } = new(
        Canvas: "#F3F5FA",
        Surface: "#FAFAFD",
        SurfaceRaised: "#FFFFFF",
        SurfaceInset: "#EAEDF5",
        SurfaceOverlay: "#FCFDFF",
        Text: "#191E31",
        TextMuted: "#4B546B",
        Border: "#69738B",
        BorderSubtle: "#B8C0D0",
        FocusRing: "#4834CD",
        Primary: "#584BE4",
        OnPrimary: "#FFFFFF",
        Success: "#126649",
        Warning: "#864509",
        Error: "#AE2438",
        Info: "#165895",
        DisabledSurface: "#E3E7EF",
        DisabledText: "#697184",
        Scrim: "rgb(21 25 50 / 0.38)",
        SuccessColors: new BzsStatusColors("#0F5C3F", "#E6F7EF", "#238364", "#CCF1DE"),
        WarningColors: new BzsStatusColors("#753B07", "#FFF4DF", "#9A5613", "#FFE7BB"),
        ErrorColors: new BzsStatusColors("#991C31", "#FFEBEE", "#BF4154", "#FFD9E0"),
        InfoColors: new BzsStatusColors("#124C85", "#E6F3FF", "#2169AA", "#CDE8FF"));

    /// <summary>
    /// Gets the independently designed built-in dark color scheme.
    /// </summary>
    public static BzsThemeColors Dark { get; } = new(
        Canvas: "#0B0C10",
        Surface: "#111217",
        SurfaceRaised: "#1D1E25",
        SurfaceInset: "#0C0D12",
        SurfaceOverlay: "#1D1E26",
        Text: "#F6F6FA",
        TextMuted: "#B9BAC7",
        Border: "#8996B1",
        BorderSubtle: "#464955",
        FocusRing: "#C3BFFF",
        Primary: "#A9A2FF",
        OnPrimary: "#171C22",
        Success: "#72D9B1",
        Warning: "#F6BD70",
        Error: "#FF96A1",
        Info: "#88C6FF",
        DisabledSurface: "#282932",
        DisabledText: "#9396AA",
        Scrim: "rgb(3 5 15 / 0.64)",
        SuccessColors: new BzsStatusColors("#97EFCB", "#12352F", "#59BD98", "#1B4840"),
        WarningColors: new BzsStatusColors("#FFD191", "#3B2B1A", "#E29D46", "#53391B"),
        ErrorColors: new BzsStatusColors("#FFB5BE", "#411E2A", "#E87988", "#572837"),
        InfoColors: new BzsStatusColors("#A4D5FF", "#152F48", "#6AADE4", "#1B4364"));

    /// <summary>
    /// Gets the complete built-in theme with independently designed light and dark schemes.
    /// </summary>
    public static BzsTheme Default { get; } = new(
        LightColors: Light,
        DarkColors: Dark,
        LightDepth: new BzsThemeDepth(
            InsetShadow: "inset 0 2px 5px rgb(32 36 75 / 0.08), inset 0 -1px 0 rgb(255 255 255 / 0.68)",
            RaisedShadow: "0 1px 3px rgb(38 38 69 / 0.07), 0 4px 12px rgb(44 40 85 / 0.06)",
            ElevatedShadow: "0 8px 28px rgb(44 39 86 / 0.09), 0 2px 5px rgb(21 21 51 / 0.05)",
            FloatingShadow: "0 2px 6px rgb(22 21 56 / 0.09), 0 16px 42px rgb(33 31 84 / 0.17)",
            ModalShadow: "0 28px 80px rgb(15 22 64 / 0.24), 0 4px 18px rgb(25 34 79 / 0.12)",
            FocusShadow: "0 0 0 3px rgb(88 75 228 / 0.24)"),
        DarkDepth: new BzsThemeDepth(
            InsetShadow: "inset 0 2px 5px rgb(0 0 0 / 0.4), inset 0 -1px 0 rgb(212 223 255 / 0.1)",
            RaisedShadow: "0 2px 6px rgb(0 0 8 / 0.24), 0 7px 16px rgb(0 0 4 / 0.14)",
            ElevatedShadow: "0 6px 28px rgb(0 0 4 / 0.25), 0 2px 6px rgb(0 0 12 / 0.2)",
            FloatingShadow: "0 3px 8px rgb(0 4 17 / 0.38), 0 16px 36px rgb(0 4 17 / 0.45)",
            ModalShadow: "0 30px 90px rgb(0 3 12 / 0.65), 0 2px 10px rgb(0 0 0 / 0.25)",
            FocusShadow: "0 0 0 3px rgb(169 162 255 / 0.28)"),
        Shape: new BzsThemeShape(
            ControlRadius: "0.625rem",
            ContainerRadius: "0.875rem",
            SmallRadius: "0.375rem",
            FloatingRadius: "0.875rem",
            ModalRadius: "1.25rem",
            BorderWidth: "1px"),
        Typography: new BzsThemeTypography(
            FontFamily: "system-ui, \"Segoe UI\", \"PingFang SC\", \"Microsoft YaHei\", \"Noto Sans CJK SC\", sans-serif",
            FontSize: "0.875rem",
            SmallFontSize: "0.75rem",
            LineHeight: "1.5",
            FontWeightRegular: "400",
            FontWeightMedium: "500",
            FontWeightSemibold: "600",
            FontWeightBold: "700"),
        Motion: new BzsThemeMotion(
            FastDuration: "120ms",
            NormalDuration: "180ms",
            SlowDuration: "240ms",
            Easing: "cubic-bezier(0.2, 0, 0, 1)"));
}
