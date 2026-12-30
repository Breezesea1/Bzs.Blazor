using Bzs.Blazor.Site.Client.Pages;

namespace Bzs.Blazor.Tests;

public sealed class MaterialExportTests
{
    [Fact]
    public void ACompleteEditedProfileRecreatesTheThemeAndBothIntegrationChoices()
    {
        var source = new MaterialSettings
        {
            Mode = BzsThemeMode.Dark, Density = BzsDensity.Comfortable, Quality = BzsGlassQuality.Basic,
            Material = BzsMaterial.Solid, Motion = BzsMotion.Off, Detailed = false,
            LightBrand = "#005695", DarkBrand = "#DDDDFF", CornerRadius = 18, BodySize = 16, Spacing = 5,
            Glass = new BzsGlassSettings { Radius = 92, Intensity = 42, Opacity = 78, Blur = 3, Saturation = 90, Refraction = 12 },
        };
        var json = MaterialExport.Json(source);
        var loaded = MaterialExport.Import(json);
        Assert.Equal(source, loaded);
        Assert.Equal(source.ToTheme(), loaded.ToTheme());
        Assert.Contains("--bzs-space-2:0.3125rem", MaterialExport.Css(loaded));
        Assert.Contains("--bzs-primary:#DDDDFF", MaterialExport.Css(loaded));
        Assert.Contains("--bzs-primary:#005695", MaterialExport.Css(loaded));
        Assert.Contains("BzsGlassSettings", MaterialExport.CSharp(loaded));
        Assert.Contains("CspNonce", MaterialExport.Razor(loaded, external: false));
        Assert.DoesNotContain("CspNonce", MaterialExport.Razor(loaded, external: true));
        Assert.Contains("BzsMotion.Off", MaterialExport.Razor(loaded, external: true));
        Assert.Equal(19, MaterialExport.Import(json.Replace("\"cornerRadius\": 18", "\"cornerRadius\": 19")).CornerRadius);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OpticalExportSuppliesItsOwnDetailedBackground(bool external)
    {
        var settings = MaterialExport.Import("""{"version":1,"quality":"Optical","detailed":true}""");
        var example = MaterialExport.Razor(settings, external);
        Assert.Contains("<BzsOpticalBackground", example);
        Assert.Contains("BzsOpticalSource.Image(", example);
        Assert.Contains("data:image/png;base64,", example);
        var ribbon = MaterialExport.Import(MaterialExport.Json(settings with { Ribbon = true }));
        var ribbonExample = MaterialExport.Razor(ribbon, external);
        Assert.Contains("data:image/svg+xml;base64,", ribbonExample);
        Assert.DoesNotContain("Bzs.Blazor.Site", ribbonExample);
        Assert.DoesNotContain("BzsOpticalSource.Image(", MaterialExport.Razor(ribbon with { Detailed = false }, external));
        Assert.DoesNotContain("Bzs.Blazor.Site", example);
        Assert.DoesNotContain("BzsOpticalSource.Image(", MaterialExport.Razor(settings with { Detailed = false }, external));
    }

    [Fact]
    public void MissingMembersUseTheVersionedDefaultsIncludingPartialGlass()
    {
        var profile = MaterialExport.Import("""{"version":1,"glass":{"opacity":91}}""");
        Assert.Equal(new MaterialSettings { Glass = new BzsGlassSettings { Opacity = 91 } }, profile);
    }

    [Theory]
    [InlineData("not JSON")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"version\":2}")]
    [InlineData("{\"version\":1,\"unknown\":true}")]
    [InlineData("{\"version\":1,\"version\":2}")]
    [InlineData("{\"version\":1,\"glass\":null}")]
    [InlineData("{\"version\":1,\"glass\":{\"intensity\":101}}")]
    [InlineData("{\"version\":1,\"mode\":789}")]
    [InlineData("{\"version\":1,\"density\":\"Huge\"}")]
    [InlineData("{\"version\":1,\"spacing\":0}")]
    [InlineData("{\"version\":1,\"bodySize\":11}")]
    [InlineData("{\"version\":1,\"cornerRadius\":-1}")]
    [InlineData("{\"version\":1,\"lightBrand\":\"red;display:none\"}")]
    public void InvalidConfigurationCannotBecomeALiveTheme(string json)
    {
        Assert.Throws<FormatException>(() => MaterialExport.Import(json));
        Assert.Equal(new MaterialSettings(), MaterialExport.Import("{\"version\":1}"));
    }
}
