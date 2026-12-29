using Bunit;

namespace Bzs.Blazor.Tests;

public sealed class ThemeExportTests
{
    [Fact]
    public void ExternalAndRuntimeRulesUseTheSameTokensAndAccessibilityOverrides()
    {
        var theme = BzsThemes.Default with
        {
            SpacingUnit = 6,
            LightColors = BzsThemes.Light with { Primary = "#234567" },
            Glass = new BzsGlassSettings { Opacity = 84 },
        };
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var view = context.Render<BzsThemeProvider>(p => p.Add(x => x.Theme, theme)
            .Add(x => x.CspNonce, "unit-example")
            .Add(x => x.ChildContent, "Preview"));
        var sheet = theme.ToStyleSheet("test-scheme");
        var id = view.Find("[data-bzs-theme-scope]").GetAttribute("data-bzs-theme-scope");
        Assert.Equal(view.Find("style").TextContent.Replace($"[data-bzs-theme-scope=\"{id}\"]", ".test-scheme"), sheet);
        Assert.Contains("--bzs-space-3:0.75rem", sheet);
        Assert.Contains("--bzs-primary:#234567", sheet);
        Assert.Contains("--bzs-glass-opacity:84%", sheet);
        Assert.Contains("prefers-reduced-motion", sheet);
        Assert.Contains("forced-colors", sheet);
    }

    [Theory]
    [InlineData("two classes")]
    [InlineData("a{}")]
    [InlineData("1bad")]
    [InlineData("x:hover")]
    public void ClassNamesCannotExtendTheSelector(string value) =>
        Assert.Throws<ArgumentException>(() => BzsThemes.Default.ToStyleSheet(value));

    [Fact]
    public void SpacingHasAValidatedRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => (BzsThemes.Default with { SpacingUnit = 0 }).ToStyleSheet("custom"));
        Assert.Throws<ArgumentOutOfRangeException>(() => (BzsThemes.Default with { SpacingUnit = 12 }).ToStyleSheet("custom"));
    }
}
