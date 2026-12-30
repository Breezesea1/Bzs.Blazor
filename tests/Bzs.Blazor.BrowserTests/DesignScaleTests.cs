using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class DesignScaleTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task BothScriptsReflowAtDoubleSizeAndUseSharedTokens(bool chinese)
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("foundation-theme").GetByRole(AriaRole.Status))
            .ToContainTextAsync(chinese ? "交互运行时已就绪" : "Interactive runtime ready");
        var sample = Page.GetByTestId("token-scales");
        await Expect(sample).ToBeVisibleAsync(new() { Timeout = 3000 });
        await Expect(sample).ToContainTextAsync(chinese ? "项目概览" : "Project overview");
        var lines = sample.GetByTestId("type-scale").Locator("span");
        var gaps = sample.GetByTestId("space-scale").Locator("i");
        var icons = sample.GetByTestId("icon-scale").GetByRole(AriaRole.Img);
        var shapes = sample.GetByTestId("corner-scale").GetByRole(AriaRole.Button);
        Assert.Equal(new[] { 32, 24, 20, 16, 14, 12 },
            await lines.EvaluateAllAsync<int[]>("nodes => nodes.map(n => parseFloat(getComputedStyle(n).fontSize))"));
        Assert.Equal(new[] { 2, 4, 8, 12, 16, 20, 24, 32, 40, 48 },
            await gaps.EvaluateAllAsync<int[]>("nodes => nodes.map(n => n.offsetWidth)"));
        Assert.Equal(new[] { 16, 20, 24 }, await icons.EvaluateAllAsync<int[]>(
            "nodes => nodes.map(n => Math.round(n.getBoundingClientRect().width))"));
        Assert.Equal(new[] { "6px", "10px", "14px", "20px", "999px", "50%" },
            await shapes.EvaluateAllAsync<string[]>("nodes => nodes.map(n => getComputedStyle(n).borderTopLeftRadius)"));
        await Page.SetViewportSizeAsync(375, 812);
        await Page.EvaluateAsync("document.documentElement.style.fontSize = '200%'");
        Assert.Equal(new[] { 64, 48, 40, 32, 28, 24 },
            await lines.EvaluateAllAsync<int[]>("nodes => nodes.map(n => parseFloat(getComputedStyle(n).fontSize))"));
        Assert.True(await sample.EvaluateAsync<bool>("el => el.scrollWidth <= el.clientWidth + 1"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PaintedSurfacesMeetTextAndEdgeContrast(bool dark)
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.English));
        var host = Page.GetByTestId("foundation-theme");
        await Expect(host.GetByRole(AriaRole.Status)).ToContainTextAsync("Interactive runtime ready");
        if (dark)
        {
            await host.GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true }).ClickAsync();
            await Expect(host).ToHaveAttributeAsync("data-bzs-theme", "dark");
        }

        var panel = host.GetByTestId("painted-sample");
        await Expect(panel).ToBeVisibleAsync(new() { Timeout = 3000 });
        await panel.ScrollIntoViewIfNeededAsync();
        var statuses = panel.GetByTestId("scheme-pair");
        Assert.Equal(4, await statuses.CountAsync());
        foreach (var row in await statuses.AllAsync())
        {
            await CheckContrastAsync(row, edge: true);
        }
        await CheckContrastAsync(panel.GetByTestId("glass-label"));
        var action = panel.GetByRole(AriaRole.Button);
        await action.HoverAsync();
        await Expect(action).ToHaveCSSAsync("background-color", dark ? "rgb(152, 206, 228)" : "rgb(27, 92, 121)");
        await CheckContrastAsync(action);
    }

    [Theory]
    [InlineData(ColorScheme.Light)]
    [InlineData(ColorScheme.Dark)]
    public async Task ClosedMobileNavigationKeepsTextReadableInForcedColors(ColorScheme scheme)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(390, 844);
        await Page.EmulateMediaAsync(new()
        {
            ColorScheme = scheme,
            ForcedColors = ForcedColors.Active,
            ReducedMotion = ReducedMotion.Reduce,
        });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.OpticalEdit, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Edit record 1", Exact = true })).ToBeEnabledAsync();
        Assert.True(await Page.EvaluateAsync<bool>("matchMedia('(forced-colors: active)').matches"));

        var open = Page.GetByRole(AriaRole.Button, new() { Name = "Open navigation", Exact = true });
        var heading = Page.GetByRole(AriaRole.Heading, new() { Name = "Optical grid edit", Level = 1 });
        await CheckHeadingAsync("initial");
        await open.ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Close navigation", Exact = true })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(open).ToBeFocusedAsync();
        await CheckHeadingAsync("after dismissal");

        async Task CheckHeadingAsync(string stage)
        {
            // Sample the composited ink as well as the paper. A translucent
            // layer over the page leaves both computed colours unchanged.
            var pixels = PngScreenshot.Load(await heading.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled }));
            var darkest = 1d;
            var lightest = 0d;
            for (var y = 0; y < pixels.Height; y++)
            {
                for (var x = 0; x < pixels.Width; x++)
                {
                    var luminance = Luminance(pixels[x, y]);
                    darkest = Math.Min(darkest, luminance);
                    lightest = Math.Max(lightest, luminance);
                }
            }
            var contrast = Contrast(darkest, lightest);
            output.WriteLine($"Painted mobile heading {scheme} {stage} contrast {contrast:F3} to 1");
            Assert.True(contrast >= 4.5, $"Forced colours {scheme} {stage} contrast {contrast:F2} to 1");
        }
    }

    [Fact]
    public async Task TheOpticalPreviewPreservesCaptionContrastWhenTheCatalogChangesTheme()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        var button = ReferenceDirectory.Find("button")!;
        await Page.GotoAsync(server.Urls.To(button.Destination, DemoDestinationUrls.English));
        var example = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Solid background" })).ToBeEnabledAsync();
        var caption = example.GetByText("Actions · 0");
        var themes = Page.GetByRole(AriaRole.Group, new() { Name = "Catalog theme" });
        foreach (var mode in new[] { "Dark", "Light" })
        {
            var choice = themes.GetByRole(AriaRole.Button, new() { Name = mode, Exact = true });
            await choice.ClickAsync();
            await Expect(choice).ToHaveAttributeAsync("aria-pressed", "true");
            await CheckContrastAsync(caption);
        }
        AssertNoUnexpectedBrowserErrors("Switching an optical preview between catalog colours");
    }

    [Theory]
    [InlineData(320, false)]
    [InlineData(390, true)]
    [InlineData(768, false)]
    public async Task CatalogToolsFitOneRowAtTheDefaultTextScale(int width, bool chinese)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(width, 844);
        var labels = DemoChrome.Read(chinese);
        await Page.GotoAsync(server.Urls.Root(chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English));
        var themes = Page.GetByRole(AriaRole.Group, new() { Name = labels.ThemeSwitcherAccessibleName });
        var language = Page.GetByRole(AriaRole.Radiogroup, new() { Name = labels.LanguageSwitcherAccessibleName });
        await Expect(language).ToBeVisibleAsync();
        var box = (await language.BoundingBoxAsync())!;
        foreach (var label in new[] { labels.ThemeLight, labels.ThemeDark, labels.ThemeSystem })
        {
            var option = themes.GetByRole(AriaRole.Button, new() { Name = label, Exact = true });
            await Expect(option).ToBeVisibleAsync();
            var target = (await option.BoundingBoxAsync())!;
            Assert.True(target.Width >= 24 && target.Height >= 24);
            Assert.InRange(target.Y + target.Height / 2, box.Y, box.Y + box.Height);
        }
        Assert.False(await Page.EvaluateAsync<bool>("document.documentElement.scrollWidth > innerWidth"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(false, true)]
    public async Task AnIndependentOpticalSourceInsideACardKeepsAnOutlinedActionReadable(bool gpu, bool dark)
    {
        BeginBrowserGateTest();
        if (!gpu)
        {
            await Page.AddInitScriptAsync("""
                const originalContext = HTMLCanvasElement.prototype.getContext;
                HTMLCanvasElement.prototype.getContext = function (kind, ...args) {
                    return kind.includes('webgl') ? null : originalContext.call(this, kind, ...args);
                };
                """);
        }
        await Page.SetViewportSizeAsync(1280, 900);
        var entry = ReferenceDirectory.Find("optical-background")!;
        await Page.GotoAsync(server.Urls.To(entry.Destination, DemoDestinationUrls.English));
        var withdraw = Page.GetByRole(AriaRole.Button, new() { Name = "Withdraw the source" });
        await Expect(withdraw).ToBeEnabledAsync();
        var area = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
        var text = area.GetByRole(AriaRole.Textbox, new() { Name = "Preview text" });
        var action = area.GetByRole(AriaRole.Button, new() { Name = "Restore text" });
        if (dark)
        {
            var night = Page.GetByRole(AriaRole.Button, new() { Name = "Dark preview" });
            await night.ClickAsync();
            await Expect(night).ToHaveAttributeAsync("aria-pressed", "true");
        }
        await Expect(action).ToHaveCSSAsync("backdrop-filter", gpu ? "none" : "blur(18px) saturate(1.35)",
            new() { Timeout = 5_000 });
        await Expect(text).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(area).ToHaveCSSAsync("color-scheme", dark ? "dark" : "light");
        await CheckContrastAsync(action);
        await CheckEdgeAsync(action);
        await text.FillAsync("Unsaved text");
        await text.PressAsync("Tab");
        await ControlContrast.AssertFocusAsync(action);
        await action.PressAsync("Enter");
        await Expect(text).ToHaveValueAsync("Orion");
        await withdraw.ClickAsync();
        await Expect(action).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Expect(text).ToHaveCSSAsync("backdrop-filter", "none");
        AssertNoUnexpectedBrowserErrors("Nested optical background");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AnIdleTextFieldHasAReadableTypingBoundary(bool dark)
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        if (dark)
        {
            var theme = Page.GetByRole(AriaRole.Group, new() { Name = "Theme mode" });
            var night = theme.GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true });
            await night.ClickAsync();
            await Expect(night).ToHaveAttributeAsync("aria-pressed", "true");
        }
        var name = Page.GetByLabel("Full name");
        await name.FillAsync("Ada");
        await name.PressAsync("Tab");
        await Expect(name).Not.ToBeFocusedAsync();
        await ControlContrast.AssertCornerAsync(name, topLeft: dark);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheDialogBoundaryIsVisibleOverAnOpticalSource(bool dark)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        var entry = ReferenceDirectory.Find("dialog")!;
        await Page.GotoAsync(server.Urls.To(entry.Destination, DemoDestinationUrls.English));
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
        var night = Page.GetByRole(AriaRole.Button, new() { Name = "Dark preview" });
        await Expect(night).ToBeEnabledAsync();
        if (dark)
        {
            await night.ClickAsync();
            await Expect(night).ToHaveAttributeAsync("aria-pressed", "true");
        }
        await preview.GetByRole(AriaRole.Button, new() { Name = "Edit draft" }).ClickAsync();
        var modal = Page.GetByRole(AriaRole.Dialog, new() { Name = "Draft content" });
        await Expect(modal).ToBeVisibleAsync();
        await Expect(modal).ToHaveCSSAsync("backdrop-filter", "none");
        await ControlContrast.AssertCornerAsync(modal, topLeft: dark);
        await modal.PressAsync("Escape");
        await Expect(modal).ToHaveCountAsync(0);
    }

    private async Task CheckEdgeAsync(ILocator target)
    {
        var pixels = PngScreenshot.Load(await target.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled }));
        var x = pixels.Width / 3;
        var fill = Luminance(pixels[x, pixels.Height / 2]);
        var boundary = new[] { 0, 1, pixels.Height - 2, pixels.Height - 1 }
            .Max(y => Contrast(fill, Luminance(pixels[x, y])));
        output.WriteLine($"Control edge contrast {boundary:F2} to 1.");
        Assert.True(boundary >= 3, $"Control edge contrast {boundary:F2} to 1.");
    }

    private async Task CheckContrastAsync(ILocator target, bool edge = false)
    {
        // Read the ink and its background at the same point in the theme
        // change. A screenshot with animations disabled finishes transitions.
        await target.EvaluateAsync("""
            async el => {
                await Promise.allSettled(el.getAnimations().filter(a => a instanceof CSSTransition).map(a => a.finished));
                await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
            }
            """);
        // Measure the background actually painted under the label, including
        // the backdrop, tint, lighting and shadows. Ignore text antialiasing.
        var text = await target.EvaluateAsync<int[]>("el => getComputedStyle(el).color.match(/[0-9]+/g).map(Number)");
        var ink = Luminance(new ScreenshotPixel((byte)text[0], (byte)text[1], (byte)text[2]));
        // CSSOM works on the strict-CSP host, including the standalone path.
        byte[] capture;
        await target.EvaluateAsync("el => el.style.setProperty('-webkit-text-fill-color','transparent','important')");
        try
        {
            capture = await target.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled });
        }
        finally
        {
            await target.EvaluateAsync("el => el.style.removeProperty('-webkit-text-fill-color')");
        }
        var pixels = PngScreenshot.Load(capture);
        var minimum = double.PositiveInfinity;
        for (var x = pixels.Width / 4; x < pixels.Width * 3 / 4; x += 3)
        {
            for (var y = pixels.Height / 3; y < pixels.Height * 2 / 3; y += 2)
            {
                minimum = Math.Min(minimum, Contrast(ink, Luminance(pixels[x, y])));
            }
        }
        output.WriteLine($"Painted text {await target.InnerTextAsync()} minimum {minimum:F3} to 1");
        Assert.True(minimum >= 4.5, $"Text contrast {minimum:F2} on {await target.InnerTextAsync()} with ink {ink:F3} and centre {pixels[pixels.Width/2, pixels.Height/2]}");
        if (edge)
        {
            var boundary = Luminance(pixels[pixels.Width / 2, 1]);
            var fill = Luminance(pixels[pixels.Width / 2, pixels.Height / 2]);
            output.WriteLine($"Painted edge {await target.InnerTextAsync()} contrast {Contrast(boundary, fill):F3} to 1");
            Assert.True(Contrast(boundary, fill) >= 3, $"Edge contrast {Contrast(boundary, fill):F2}");
        }
    }

    private static double Contrast(double a, double b) => (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);

    private static double Luminance(ScreenshotPixel pixel)
    {
        static double Channel(byte value)
        {
            var c = value / 255d;
            return c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4);
        }
        return Channel(pixel.R) * .2126 + Channel(pixel.G) * .7152 + Channel(pixel.B) * .0722;
    }
}
