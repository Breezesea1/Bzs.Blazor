using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class CatalogAccessibilityTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task MaterialLabTabsFromPreviewToAppearanceAndJsonOnMobile()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(390, 844);
        await OpenLabAsync();

        var preview = Page.GetByRole(AriaRole.Textbox, new() { Name = "Project name", Exact = true });
        var source = Page.GetByRole(AriaRole.Button, new() { Name = "Remove optical source", Exact = true });
        var appearance = Page.GetByRole(AriaRole.Combobox, new() { Name = "Colour scheme", Exact = true });
        var reset = Page.GetByRole(AriaRole.Button, new() { Name = "Reset appearance", Exact = true });
        var json = ThemeJson(Page);
        var skip = Page.GetByRole(AriaRole.Link, new() { Name = "Skip to catalog content", Exact = true });
        await skip.PressAsync("Enter");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(preview).ToBeFocusedAsync(new() { Timeout = 3000 });

        await source.PressAsync("Tab");
        await Expect(appearance).ToBeFocusedAsync();
        await Expect(appearance).ToBeInViewportAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(source).ToBeFocusedAsync();
        await Expect(source).ToBeInViewportAsync();
        await reset.PressAsync("Tab");
        await Expect(json).ToBeFocusedAsync();
        await Expect(json).ToBeInViewportAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(reset).ToBeFocusedAsync();
        await Expect(reset).ToBeInViewportAsync();
    }

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async Task ThemeJsonHasAReadableRestingEdgeAndKeyboardFocus(string theme)
    {
        BeginBrowserGateTest(theme);
        await OpenLabAsync();
        await SetThemeAsync(theme);
        var json = ThemeJson(Page);
        var label = json.Locator("..");
        var capture = PngScreenshot.Load(await label.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        var x = capture.Width / 2;
        var edge = capture.Height - 2;
        var outside = Contrast(capture[x, edge], capture[x, 12]);
        var inside = Contrast(capture[x, edge], capture[x, edge - 6]);
        output.WriteLine($"{theme} JSON boundary outside {outside:F2}:1, inside {inside:F2}:1");
        Assert.True(Math.Min(outside, inside) >= 3, $"Expected a 3:1 input edge, measured {outside:F2}:1 outside and {inside:F2}:1 inside.");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Reset appearance", Exact = true }).PressAsync("Tab");
        await Expect(json).ToBeFocusedAsync();
        await Expect(json).ToHaveCSSAsync("outline-style", "solid");
        await Expect(json).ToHaveCSSAsync("outline-width", "2px");
        await Expect(json).ToHaveCSSAsync("outline-offset", "2px");
    }

    [Fact]
    public async Task SmallCoarsePointerNavigationKeepsComfortableHitArea()
    {
        BeginBrowserGateTest();
        var touch = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ViewportSize = new() { Width = 390, Height = 844 },
        });
        await touch.GotoAsync(server.Urls.To(DemoCatalogDestinations.MaterialLab, DemoDestinationUrls.English));
        Assert.True(await touch.EvaluateAsync<bool>("matchMedia('(pointer: coarse)').matches"));
        await touch.GetByRole(AriaRole.Button, new() { Name = "Open navigation", Exact = true }).TapAsync();
        var overview = Navigation(touch).GetByRole(AriaRole.Link, new() { Name = "Overview", Exact = true });
        await Expect(overview).ToBeVisibleAsync();
        var bounds = (await overview.BoundingBoxAsync())!;
        output.WriteLine($"390px coarse pointer navigation target measured {bounds.Width:F1} × {bounds.Height:F1} CSS px.");
        Assert.True(bounds.Height >= 44, $"Expected a 44px target, measured {bounds.Height:F1}px.");
        await overview.TapAsync();
        await Expect(touch.GetByTestId("landing-page")).ToBeVisibleAsync();
    }

    [ChromiumTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async Task ReducedTransparencyNavigationMaintainsTextContrast(string theme)
    {
        BeginBrowserGateTest(theme);
        var cdp = await Context.NewCDPSessionAsync(Page);
        await cdp.SendAsync("Emulation.setEmulatedMedia", new Dictionary<string, object>
        {
            ["features"] = new[] { new { name = "prefers-reduced-transparency", value = "reduce" } },
        });
        await OpenLabAsync();
        Assert.True(await Page.EvaluateAsync<bool>("matchMedia('(prefers-reduced-transparency: reduce)').matches"));
        await SetThemeAsync(theme);
        var navigation = Navigation(Page);
        var overview = navigation.GetByRole(AriaRole.Link, new() { Name = "Overview", Exact = true });
        var selected = navigation.GetByRole(AriaRole.Link, new() { Name = "Material Lab", Exact = true });
        var ordinary = await MeasureTextContrastAsync(overview);
        var active = await MeasureTextContrastAsync(selected);
        await overview.HoverAsync();
        var hover = await MeasureTextContrastAsync(overview);
        output.WriteLine($"{theme} reduced transparency navigation default {ordinary:F2}:1, selected {active:F2}:1, hover {hover:F2}:1.");
        Assert.True(ordinary >= 4.5, $"Default contrast was {ordinary:F2}:1.");
        Assert.True(active >= 4.5, $"Selected contrast was {active:F2}:1.");
        Assert.True(hover >= 4.5, $"Hover contrast was {hover:F2}:1.");
    }

    private async Task OpenLabAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.MaterialLab, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Combobox, new() { Name = "Colour scheme", Exact = true })).ToBeEnabledAsync();
    }

    private async Task SetThemeAsync(string theme)
    {
        var button = Page.GetByRole(AriaRole.Group, new() { Name = "Catalog theme", Exact = true })
            .GetByRole(AriaRole.Button, new() { Name = theme, Exact = true });
        await button.ClickAsync();
        await Expect(button).ToHaveAttributeAsync("aria-pressed", "true");
    }

    private static ILocator Navigation(IPage page) =>
        page.GetByRole(AriaRole.Navigation, new() { Name = "Bzs.Blazor catalog", Exact = true });

    private static ILocator ThemeJson(IPage page) =>
        page.GetByRole(AriaRole.Textbox, new() { Name = "Theme JSON", Exact = true });

    private static async Task<double> MeasureTextContrastAsync(ILocator link)
    {
        var fore = await link.EvaluateAsync<int[]>(
            """
            link => {
                const canvas = document.createElement('canvas');
                const pixel = canvas.getContext('2d');
                pixel.fillStyle = getComputedStyle(link).color;
                pixel.fillRect(0, 0, 1, 1);
                return Array.from(pixel.getImageData(0, 0, 1, 1).data);
            }
            """);
        var pixels = PngScreenshot.Load(await link.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled }));
        return Contrast(new ScreenshotPixel((byte)fore[0], (byte)fore[1], (byte)fore[2]), pixels[pixels.Width - 10, pixels.Height / 2]);
    }

    private static double Contrast(ScreenshotPixel first, ScreenshotPixel second)
    {
        static double Channel(byte value)
        {
            var rgb = value / 255d;
            return rgb <= .04045 ? rgb / 12.92 : Math.Pow((rgb + .055) / 1.055, 2.4);
        }

        static double Luminance(ScreenshotPixel pixel) =>
            .2126 * Channel(pixel.R) + .7152 * Channel(pixel.G) + .0722 * Channel(pixel.B);

        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }

    private sealed class ChromiumTheoryAttribute : TheoryAttribute
    {
        public ChromiumTheoryAttribute()
        {
            if (Environment.GetEnvironmentVariable("BROWSER") is "firefox" or "webkit")
            {
                Skip = "Reduced transparency preference emulation requires Chromium CDP.";
            }
        }
    }
}
