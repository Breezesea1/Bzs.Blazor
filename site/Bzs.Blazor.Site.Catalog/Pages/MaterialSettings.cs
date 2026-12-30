using System.Globalization;

namespace Bzs.Blazor.Site.Client.Pages;

internal sealed record MaterialSettings
{
    [System.Text.Json.Serialization.JsonRequired]
    public int Version { get; init; } = 1;
    public BzsThemeMode Mode { get; init; } = BzsThemeMode.Light;
    public BzsDensity Density { get; init; } = BzsDensity.Auto;
    public BzsGlassQuality Quality { get; init; } = BzsGlassQuality.Optical;
    public BzsMaterial Material { get; init; } = BzsMaterial.Glass;
    public BzsMotion Motion { get; init; } = BzsMotion.Smooth;
    public BzsGlassSettings Glass { get; init; } = new();
    public bool Detailed { get; init; } = true;
    // Existing v1 documents without this property keep their calibration pattern.
    public bool Ribbon { get; init; }
    public string LightBrand { get; init; } = BzsThemes.Light.Primary;
    public string DarkBrand { get; init; } = BzsThemes.Dark.Primary;
    public int CornerRadius { get; init; } = 10;
    public int BodySize { get; init; } = 14;
    public int Spacing { get; init; } = 4;

    internal BzsTheme ToTheme() => BzsThemes.Default with
    {
        LightColors = BzsThemes.Light with { Primary = LightBrand, OnPrimary = Foreground(LightBrand) },
        DarkColors = BzsThemes.Dark with { Primary = DarkBrand, OnPrimary = Foreground(DarkBrand) },
        Shape = BzsThemes.Default.Shape with { ControlRadius = Rem(CornerRadius) },
        Typography = BzsThemes.Default.Typography with { FontSize = Rem(BodySize) },
        SpacingUnit = Spacing,
        Glass = Glass,
    };

    internal static string Rem(int pixels) => (pixels / 16m).ToString(CultureInfo.InvariantCulture) + "rem";

    // Prefer the original dark ink where its contrast is sufficient.
    internal static string Foreground(string color)
    {
        if (color is not { Length: 7 } || color[0] != '#' || color.Skip(1).Any(static c => !char.IsAsciiHexDigit(c)))
        {
            throw new ArgumentException("Expected a six-digit hex colour.", nameof(color));
        }

        static double Linear(double channel) => channel <= .04045 ? channel / 12.92 : Math.Pow((channel + .055) / 1.055, 2.4);
        double Channel(int start) => Linear(int.Parse(color.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d);
        var luminance = .2126 * Channel(1) + .7152 * Channel(3) + .0722 * Channel(5);
        if (1.05 / (luminance + .05) >= 4.5)
        {
            return "#FFFFFF";
        }

        return (luminance + .05) / .0613 >= 4.5 ? "#171C22" : "#000000";
    }
}
