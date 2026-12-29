using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class OpticalRefractionTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task ATranslucentImageContributesItsOpacityOnceToTheGlass()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        // Compare equal black and white stripes through the same idle field.
        // On the left they have half the opacity of the ones on the right.
        await Page.AddInitScriptAsync("""
            const src = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, "src");
            const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="256">
                <defs><pattern id="bars" width="16" height="256" patternUnits="userSpaceOnUse">
                    <path fill="black" d="M0 0h8v256H0z"/>
                    <path fill="white" d="M8 0h8v256H8z"/>
                </pattern></defs>
                <rect width="512" height="256" opacity=".5" fill="url(#bars)"/>
                <rect x="512" width="512" height="256" fill="url(#bars)"/>
            </svg>`;
            Object.defineProperty(HTMLImageElement.prototype, "src", {
                ...src,
                set(url) {
                    if (this.crossOrigin === "anonymous" && url.startsWith("data:image/svg+xml")) {
                        url = "data:image/svg+xml;base64," + btoa(svg);
                    }
                    src.set.call(this, url);
                }
            });
            """);
        await Page.GotoAsync(server.Urls.To(ReferenceDirectory.Find("text-input")!.Destination, DemoDestinationUrls.English));
        var field = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" }).GetByRole(AriaRole.Textbox);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Compare glass" }).ClickAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Disable blur" }).ClickAsync();
        await Expect(field).ToHaveCSSAsync("--bzs-glass-blur", "0px");
        await Expect(field).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(field).ToHaveAttributeAsync("data-bzs-optical-active", "");
        await Page.Mouse.MoveAsync(0, 0);
        await Page.EvaluateAsync("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))");
        var png = PngScreenshot.Load(await field.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        // Stay clear of the outside reflection and the seam between the two bands.
        var length = png.Width / 6;
        var centre = png.Width / 2;
        int StripeRange(int start)
        {
            var row = Enumerable.Range(start, length).Select(x => png[x, png.Height / 2].R).ToArray();
            return row.Max() - row.Min();
        }

        var translucent = StripeRange(centre - length - 4);
        var opaque = StripeRange(centre + 4);
        output.WriteLine($"Stripe detail at half opacity {translucent}, opaque {opaque}.");
        Assert.True(opaque >= 25);
        Assert.InRange((double)translucent / opaque, .43, .57);
        AssertNoUnexpectedBrowserErrors("Optical image alpha");
    }

    [Theory]
    [InlineData("stack", "待审", "已完成")]
    [InlineData("split-button", "保存", "其他保存方式")]
    public async Task BothCompactSurfacesRefractAndBlurTheirOwnBackdrop(string slug, string first, string second)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.GotoAsync(server.Urls.To(ReferenceDirectory.Find(slug)!.Destination, DemoDestinationUrls.Chinese));
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "组件预览", Exact = true });
        await Page.GetByRole(AriaRole.Button, new() { Name = "深色预览", Exact = true }).ClickAsync();
        await Page.Mouse.MoveAsync(0, 0);
        foreach (var label in new[] { first, second })
        {
            var face = slug == "stack"
                ? preview.Locator("[data-bzs-badge-severity]").Filter(new() { HasText = label })
                : preview.GetByRole(AriaRole.Button, new() { Name = label, Exact = true });
            await Expect(face).ToHaveAttributeAsync("data-bzs-optical-active", "");
            Assert.InRange((await face.BoundingBoxAsync())!.Width, 24, 120);
            await AssertOpticalResponseAsync(face);
        }

        if (slug == "split-button")
        {
            await preview.GetByRole(AriaRole.Button, new() { Name = first, Exact = true }).ClickAsync();
            await preview.GetByRole(AriaRole.Button, new() { Name = second }).ClickAsync();
            await Page.GetByRole(AriaRole.Menuitem, new() { Name = "另存副本" }).ClickAsync();
            await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("保存 1 · 副本 1");
        }
        AssertNoUnexpectedBrowserErrors(slug);
    }

    [Theory]
    [InlineData("icon-button")]
    [InlineData("menu")]
    [InlineData("menu-item")]
    [InlineData("popover")]
    public async Task SmallActionsShowBothEffectsBeforeOpeningThePreviewSettings(string slug)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.GotoAsync(server.Urls.To(ReferenceDirectory.Find(slug)!.Destination, DemoDestinationUrls.Chinese));
        var dark = Page.GetByRole(AriaRole.Button, new() { Name = "深色预览", Exact = true });
        await Expect(dark).ToBeEnabledAsync();
        await dark.PressAsync("Enter");
        await Expect(dark).ToHaveAttributeAsync("aria-pressed", "true");
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "组件预览", Exact = true });
        var action = preview.GetByRole(AriaRole.Button);
        await Expect(action).ToHaveCSSAsync("backdrop-filter", "none");
        // The button can have no native filter even before the first
        // optical frame. Synchronise on presentation before comparing pixels.
        await Expect(action).ToHaveAttributeAsync("data-bzs-optical-active", "");
        // A wide, smooth ribbon can look flat under a single small button.
        // Require detail well above a one- or two-level rounding difference.
        await AssertOpticalResponseAsync(action, minimumChannelDelta: 8);
        AssertNoUnexpectedBrowserErrors($"Small optical action {slug}");
    }

    [Fact]
    public async Task ScopedRefractionMovesThePatternAtTheEdgeWithoutInterruptingTheEdit()
    {
        BeginBrowserGateTest();
        await OpenCalibrationSceneAsync();
        var slider = Page.GetByRole(AriaRole.Slider, new() { Name = "Refraction", Exact = true });
        await Expect(slider).ToBeEnabledAsync();
        var panel = Page.GetByTestId("material-preview-panel");
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 8_000 });
        var draft = panel.GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        await draft.FillAsync("Unsubmitted edit");
        var zero = await CaptureAsync(slider, panel, 0);
        await draft.EvaluateAsync("input => { input.setSelectionRange(0, 11); window.originalDraft = input; }");
        var ten = await CaptureAsync(slider, panel, 10);
        var twenty = await CaptureAsync(slider, panel, 20);

        var shiftAtTen = PatternShift(ten[0], zero[0]);
        var shiftAtTwenty = PatternShift(twenty[0], zero[0]);
        output.WriteLine($"Edge pattern shift relative to 0px: {shiftAtTen}px at 10px, {shiftAtTwenty}px at 20px.");
        Assert.True(Math.Abs(shiftAtTen) >= 2 && Math.Abs(shiftAtTwenty) > Math.Abs(shiftAtTen) &&
            Math.Abs(shiftAtTwenty - 2 * shiftAtTen) <= 2,
            $"Expected twice the edge displacement at 20px as at 10px. Measured {shiftAtTen}px and {shiftAtTwenty}px against 0px.");
        Assert.InRange(PatternShift(ten[1], zero[1]), -1, 1);
        Assert.InRange(PatternShift(twenty[1], zero[1]), -1, 1);
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(draft).ToBeFocusedAsync();
        await Expect(draft).ToHaveValueAsync("Unsubmitted edit");
        Assert.True(await draft.EvaluateAsync<bool>(
            "input => input === originalDraft && input.selectionStart === 0 && input.selectionEnd === 11"));
    }

    [Fact]
    public async Task OpticalGlassFiltersDetailAndChromaButLeavesARefractedRim()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await OpenCalibrationSceneAsync();
        var panel = Page.GetByTestId("material-preview-panel");
        var blur = Page.GetByRole(AriaRole.Slider, new() { Name = "Blur", Exact = true });
        var saturation = Page.GetByRole(AriaRole.Slider, new() { Name = "Saturation", Exact = true });
        await Expect(blur).ToBeEnabledAsync();
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 8_000 });
        var draft = panel.GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        await draft.FillAsync("Still editing");

        await AdjustAsync(blur, 0, "--bzs-glass-blur", "0px");
        var sharp = await CaptureBandAsync();
        await AdjustAsync(saturation, 0, "--bzs-glass-saturation", "0%");
        var grey = await CaptureBandAsync();
        await AdjustAsync(saturation, 135, "--bzs-glass-saturation", "135%");
        await AdjustAsync(blur, 24, "--bzs-glass-blur", "24px");
        var soft = await CaptureBandAsync();
        output.WriteLine($"Stripe detail at 0px and 24px: centre {sharp.Centre:F1} to {soft.Centre:F1}, " +
            $"edge {sharp.Edge:F1} to {soft.Edge:F1}, rim {soft.Rim:F1}. Chroma {sharp.Chroma:F1} to {grey.Chroma:F1}.");
        Assert.True(sharp.Centre > 30 && soft.Centre < sharp.Centre * .6,
            $"Blur must soften the refracted source. Sharp {sharp.Centre:F1}, blurred {soft.Centre:F1}");
        Assert.True(soft.Edge < sharp.Edge * .8,
            $"Blur must still soften the outer edge. Sharp {sharp.Edge:F1}, blurred {soft.Edge:F1}");
        Assert.True(soft.Rim > soft.Centre * 1.5 && soft.Rim >= 40, "The curved rim lost the source pattern.");
        Assert.True(sharp.Chroma > grey.Chroma + 24, "Reduced saturation left the coloured source unchanged.");
        await Expect(draft).ToHaveValueAsync("Still editing");
        await Expect(draft).ToBeFocusedAsync();

        async Task AdjustAsync(ILocator control, int value, string css, string expected)
        {
            await control.EvaluateAsync("""
                (slider, value) => {
                    slider.value = value;
                    slider.dispatchEvent(new Event('input', { bubbles: true }));
                }
                """, value);
            await Expect(panel).ToHaveCSSAsync(css, expected);
            await Page.EvaluateAsync("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))");
        }

        async Task<(double Centre, double Edge, double Rim, double Chroma)> CaptureBandAsync()
        {
            var image = PngScreenshot.Load(await panel.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
            // The leading title and all controls lie outside the sampled bands.
            var columns = Enumerable.Range(image.Width / 2, image.Width / 2 - 44).ToArray();
            double Range(int y) => columns.Max(x => image[x, y].R) - columns.Min(x => image[x, y].R);
            // Sample just inside the highlight as well as the wider refracting band.
            return (Range(34), Range(3), Range(8), columns.Average(x => Math.Abs(image[x, 34].R - image[x, 34].B)));
        }
    }

    [Fact]
    public async Task TheProjectNavigationExampleRefractsItsOwnBackground()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(server.Urls.To(ReferenceDirectory.Find("navigation-drawer")!.Destination, DemoDestinationUrls.English));
        var dark = Page.GetByRole(AriaRole.Button, new() { Name = "Dark preview", Exact = true });
        await Expect(dark).ToBeEnabledAsync();
        await dark.ClickAsync();
        await Expect(dark).ToHaveAttributeAsync("aria-pressed", "true");
        var open = Page.GetByRole(AriaRole.Button, new() { Name = "Open project navigation", Exact = true });
        await open.PressAsync("Enter");
        var navigation = Page.GetByRole(AriaRole.Navigation, new() { Name = "Project navigation", Exact = true });
        await Expect(navigation.GetByRole(AriaRole.Button, new() { Name = "Archived projects" })).ToBeVisibleAsync();

        // The catalog sidebar has its own custom colour. A nested example
        // must still respond to both optical settings over the ribbon.
        await AssertOpticalResponseAsync(navigation, belowCommands: true);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(navigation).ToBeHiddenAsync();
        await Expect(open).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("Navigation drawer optics");
    }

    [Fact]
    public async Task TheOpticalExampleShowsBothBlurAndRefractionBeforeSourceWithdrawal()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.GotoAsync(server.Urls.To(ReferenceDirectory.Find("optical-background")!.Destination, DemoDestinationUrls.English));
        var withdraw = Page.GetByRole(AriaRole.Button, new() { Name = "Withdraw the source", Exact = true });
        await Expect(withdraw).ToBeEnabledAsync();
        var action = Page.GetByRole(AriaRole.Button, new() { Name = "Restore text", Exact = true });
        await Expect(action).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 8_000 });
        await AssertOpticalResponseAsync(action);
        await withdraw.PressAsync("Space");
        await Expect(action).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        AssertNoUnexpectedBrowserErrors("Optical source detail");
    }

    [Fact]
    public async Task TheTooltipPreviewShowsBlurAndRefractionOverFineDetail()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.GotoAsync(server.Urls.To(ReferenceDirectory.Find("tooltip")!.Destination, DemoDestinationUrls.Chinese));
        var dark = Page.GetByRole(AriaRole.Button, new() { Name = "深色预览", Exact = true });
        await Expect(dark).ToBeEnabledAsync();
        await dark.ClickAsync();
        await Expect(dark).ToHaveAttributeAsync("aria-pressed", "true");
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "组件预览", Exact = true });
        await preview.GetByRole(AriaRole.Button, new() { Name = "刷新", Exact = true }).HoverAsync();
        var tooltip = preview.GetByRole(AriaRole.Tooltip);
        await Expect(tooltip).ToHaveTextAsync("重新读取当前列表。");
        await Expect(tooltip).ToHaveCSSAsync("backdrop-filter", "none");
        await AssertOpticalResponseAsync(tooltip);
        AssertNoUnexpectedBrowserErrors("Tooltip optical detail");
    }

    [Theory]
    [InlineData("text-input", false)]
    [InlineData("text-input", true)]
    [InlineData("optical-background", false)]
    public async Task ComparingGlassInPlacePreservesTheDraftAndCopiedExample(string slug, bool chinese)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(chinese ? 390 : 1280, 920);
        var culture = chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English;
        await Page.GotoAsync(server.Urls.To(ReferenceDirectory.Find(slug)!.Destination, culture));
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = chinese ? "组件预览" : "Component preview" });
        var field = preview.GetByRole(AriaRole.Textbox);
        var compare = Button("光学对照", "Compare glass");
        await Expect(compare).ToBeEnabledAsync();
        await field.FillAsync("Keep this draft");
        var example = Page.GetByRole(AriaRole.Main).Locator("pre code");
        var original = await example.InnerTextAsync();
        await compare.PressAsync("Enter");
        await Expect(compare).ToHaveAttributeAsync("aria-expanded", "true");
        var texture = Button("细纹背景", "Fine stripes");
        if (slug == "text-input")
        {
            await texture.PressAsync("Space");
            await Expect(texture).ToHaveAttributeAsync("aria-pressed", "true");
        }
        else
        {
            await Expect(texture).ToHaveCountAsync(0);
        }

        var blur = Button("关闭模糊", "Disable blur");
        var refraction = Button("关闭折射", "Disable refraction");
        await blur.PressAsync("Space");
        await Expect(field).ToHaveCSSAsync("--bzs-glass-blur", "0px");
        await Expect(field).ToHaveCSSAsync("--bzs-glass-refraction", "10px");
        await refraction.PressAsync("Enter");
        await Expect(field).ToHaveCSSAsync("--bzs-glass-refraction", "0px");
        await Expect(field).ToHaveCSSAsync("--bzs-glass-blur", "0px");
        await blur.PressAsync("Space");
        await Expect(field).ToHaveCSSAsync("--bzs-glass-blur", "18px");
        await Expect(refraction).ToHaveAttributeAsync("aria-pressed", "true");
        var solid = Button("纯色背景", "Solid background");
        await solid.PressAsync("Space");
        await Expect(refraction).ToBeHiddenAsync();
        await Expect(field).ToHaveValueAsync("Keep this draft");
        await solid.PressAsync("Space");
        await Expect(refraction).ToHaveAttributeAsync("aria-pressed", "true");
        await Button("恢复光学默认值", "Reset optics").PressAsync("Space");
        await Expect(field).ToHaveCSSAsync("--bzs-glass-refraction", "10px");
        await Expect(refraction).ToHaveAttributeAsync("aria-pressed", "false");
        if (slug == "text-input") await Expect(texture).ToHaveAttributeAsync("aria-pressed", "false");
        await compare.PressAsync("Enter");
        await Expect(blur).ToBeHiddenAsync();
        await Expect(field).ToHaveValueAsync("Keep this draft");
        Assert.Equal(original, await example.InnerTextAsync());
        Assert.True(await Page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
        AssertNoUnexpectedBrowserErrors("Optical comparison");

        ILocator Button(string zh, string en) =>
            Page.GetByRole(AriaRole.Button, new() { Name = chinese ? zh : en, Exact = true });
    }

    private async Task AssertOpticalResponseAsync(ILocator area, bool belowCommands = false, int minimumChannelDelta = 3)
    {
        var original = await CaptureAsync();
        await area.EvaluateAsync("n => n.style.setProperty('--bzs-glass-refraction', '0px')");
        var straight = await CaptureAsync();
        await area.EvaluateAsync("""
            n => {
                n.style.removeProperty('--bzs-glass-refraction');
                n.style.setProperty('--bzs-glass-blur', '0px');
            }
            """);
        var sharp = await CaptureAsync();
        await area.EvaluateAsync("n => n.style.removeProperty('--bzs-glass-blur')");
        var restored = await CaptureAsync();
        var refraction = ChangedPixels(straight);
        var blur = ChangedPixels(sharp);
        var noise = ChangedPixels(restored);
        output.WriteLine($"Pixels changed by refraction {refraction}, blur {blur}, repeat {noise}.");
        Assert.True(refraction > noise + 40 && blur > noise + 40,
            $"Expected visible refraction and blur on the displayed surface. Changed {refraction} and {blur}, repeat {noise}.");

        async Task<PngScreenshot> CaptureAsync()
        {
            await Page.EvaluateAsync("() => new Promise(r => requestAnimationFrame(() => requestAnimationFrame(r)))");
            return PngScreenshot.Load(await area.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        }

        int ChangedPixels(PngScreenshot frame)
        {
            Assert.Equal((original.Width, original.Height), (frame.Width, frame.Height));
            // On a drawer, sample below the navigation commands and their focus rings.
            var changed = 0;
            for (var y = belowCommands ? original.Height * 2 / 3 : 0; y < original.Height; y++)
            for (var x = 0; x < (belowCommands ? original.Width / 2 : original.Width); x++)
            {
                var a = original[x, y];
                var b = frame[x, y];
                if (Math.Abs(a.R - b.R) >= minimumChannelDelta || Math.Abs(a.G - b.G) >= minimumChannelDelta ||
                    Math.Abs(a.B - b.B) >= minimumChannelDelta) changed++;
            }
            return changed;
        }
    }

    private async Task OpenCalibrationSceneAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.MaterialLab, DemoDestinationUrls.English));
        var background = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background", Exact = true });
        await Expect(background).ToBeEnabledAsync();
        await background.SelectOptionAsync(new SelectOptionValue { Label = "Calibration stripes" });
        await Expect(Page.GetByTestId("material-export-runtime")).ToContainTextAsync("data:image/png;base64,");
    }

    private async Task<int[][]> CaptureAsync(ILocator slider, ILocator panel, int refraction)
    {
        // Changing the range without clicking lets the visitor's draft retain focus.
        await slider.EvaluateAsync(
            """
            (slider, refraction) => {
                slider.value = refraction;
                slider.dispatchEvent(new Event('input', { bubbles: true }));
            }
            """, refraction);
        await Expect(panel).ToHaveCSSAsync("--bzs-glass-refraction", $"{refraction}px");
        await Page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
        var png = await panel.ScreenshotAsync(new() { Scale = ScreenshotScale.Css });
        return await Page.EvaluateAsync<int[][]>(
            """
            async png => {
                const bytes = Uint8Array.from(atob(png), char => char.charCodeAt(0));
                const image = await createImageBitmap(new Blob([bytes], { type: 'image/png' }));
                const canvas = document.createElement('canvas');
                canvas.width = image.width;
                canvas.height = image.height;
                const ctx = canvas.getContext('2d');
                ctx.drawImage(image, 0, 0);
                image.close();
                return [8, 28].map(y => {
                    const { data } = ctx.getImageData(0, y, canvas.width, 1);
                    return Array.from({ length: canvas.width }, (_, x) => data[x * 4]);
                });
            }
            """, Convert.ToBase64String(png));
    }

    private static int PatternShift(int[] pixels, int[] reference) => Enumerable.Range(-32, 65).MaxBy(offset =>
    {
        // Sample the straight part of the bevel and omit the rounded corners.
        const int inset = 44;
        var columns = Enumerable.Range(inset, pixels.Length - 2 * inset);
        return -columns.Sum(x => Math.Pow(pixels[x] - reference[x + offset], 2));
    });
}
