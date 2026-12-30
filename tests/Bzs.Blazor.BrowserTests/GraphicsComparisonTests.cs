using Bzs.Blazor.Site.Client.Components;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GraphicsComparisonTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task GalleryRetainsTheAcceptedItemAndFocusThroughLossAndRecovery()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        await Scene.SelectOptionAsync("Gallery");
        var gallery = Lab.GetByRole(AriaRole.Region, new() { Name = "Signal gallery" });
        var next = gallery.GetByRole(AriaRole.Button, new() { Name = "Next item" });
        await next.PressAsync("Enter");
        await Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Beacon");
        await Expect(Canvas).ToBeVisibleAsync();
        await Expect(gallery.GetByRole(AriaRole.Group, new() { Name = "Beacon" })).ToBeVisibleAsync();
        var dimensions = (await Canvas.BoundingBoxAsync())!;
        Assert.InRange(dimensions.Width / dimensions.Height, 1.75f, 1.81f);
        await using var gl = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
        await using var extension = await gl.EvaluateHandleAsync("gl => gl.getExtension('WEBGL_lose_context')");
        await extension.EvaluateAsync("extension => extension.loseContext()");
        await Expect(Canvas).ToBeHiddenAsync();
        await Expect(next).ToBeFocusedAsync();
        await Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Beacon");
        await next.PressAsync("ArrowRight");
        await Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Orbit");
        await Expect(gallery.GetByRole(AriaRole.Group, new() { Name = "Orbit" })).ToBeVisibleAsync();
        await extension.EvaluateAsync("extension => extension.restoreContext()");
        await Expect(Canvas).ToBeVisibleAsync();
        await Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Orbit");
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(Canvas).ToBeHiddenAsync();
        await next.PressAsync("Home");
        await Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Harbor");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Releases", Exact = true }).ClickAsync();
        await Page.WaitForFunctionAsync("gl => gl.isContextLost()", gl);
        AssertNoUnexpectedBrowserErrors("gallery browsing and recovery");
    }

    [Fact]
    public async Task FluidReadingStartsAFreshWindowAfterAnIdleGap()
    {
        BeginBrowserGateTest();
        await StartControlledFluidSampleAsync();
        await ScheduleFluidDrawsAsync([0, .. Enumerable.Range(0, 49).Select(frame => 2600 + frame * 33)]);

        await Page.Clock.RunForAsync(2733);
        Assert.Equal("Collecting draw sample", await Reading.InnerTextAsync());

        await Page.Clock.RunForAsync(1400);
        await Expect(Reading).ToContainTextAsync("30.3 frames/s · 33.0 ms/frame");
        await Expect(Reading).ToContainTextAsync("47 draws / 1,518 ms");
        AssertNoUnexpectedBrowserErrors("fluid sample after an idle gap");
    }

    [Fact]
    public async Task FluidReadingDistinguishesSparseRecentDrawsFromIdle()
    {
        BeginBrowserGateTest();
        await StartControlledFluidSampleAsync();
        await ScheduleFluidDrawsAsync([1300, 1900, 2500, 3100, 3700, 4300, 4900, 5500, 6100]);

        await Page.Clock.RunForAsync(3201);
        Assert.Equal("Unavailable · too few draws", await Reading.InnerTextAsync());

        await Page.Clock.RunForAsync(2900);
        await Expect(Reading).ToContainTextAsync("1.7 frames/s · 600.0 ms/frame");

        await Page.Clock.RunForAsync(750);
        await Expect(Reading).ToContainTextAsync("Idle · move the pointer");
        AssertNoUnexpectedBrowserErrors("fluid sample with sparse draws");
    }

    [Fact]
    public async Task OpticalSourceIncludesItsStageStylesAndReflectsTheSelectedPreview()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        await Lab.GetByText("Current scene source", new() { Exact = true }).ClickAsync();
        var razor = Lab.Locator("pre[aria-label='Razor']");
        await Expect(razor).ToContainTextAsync("href=\"optical-stage.css\"");
        var css = Lab.Locator("pre[aria-label='optical-stage.css']");
        await Expect(css).ToBeVisibleAsync();
        await Expect(css).ToContainTextAsync("grid-area: 1 / 1");
        await Expect(css).ToContainTextAsync("pointer-events: none");
        await Expect(razor).ToContainTextAsync("aria-hidden=\"true\"");
        await Expect(razor).ToContainTextAsync("BzsShaderBackground.Waves");
        await Expect(razor).ToContainTextAsync("BzsLensTreatment.LiquidGlass");
        await Expect(razor).ToContainTextAsync("BzsMotion.Smooth");
        await Expect(razor).ToContainTextAsync("BzsEffectQuality.Medium");
        Assert.Equal(GraphicsComparisonLab.VerificationOpticalRazor(), await razor.TextContentAsync(),
            ignoreLineEndingDifferences: true);

        await Lab.GetByRole(AriaRole.Combobox, new() { Name = "Comparison quality" }).SelectOptionAsync("High");
        await Lab.GetByRole(AriaRole.Combobox, new() { Name = "Comparison theme" }).SelectOptionAsync("Dark");
        var source = Lab.GetByRole(AriaRole.Checkbox, new() { Name = "Supply shared canvas" });
        await source.UncheckAsync();
        await Expect(razor).ToContainTextAsync("BzsThemeMode.Dark");
        await Expect(razor).ToContainTextAsync("BzsEffectQuality.High");
        await Expect(razor).Not.ToContainTextAsync("BzsShaderSurface");
        await Expect(razor).ToContainTextAsync("BzsLensSurface");
        await Expect(css).ToBeVisibleAsync();

        await Lab.GetByRole(AriaRole.Button, new() { Name = "Stop comparison" }).PressAsync("Enter");
        await Expect(razor).ToContainTextAsync("BzsMotion.Off");
        AssertNoUnexpectedBrowserErrors("optical comparison source");
    }

    [Fact]
    public async Task ComparisonSamplesTheSelectedCanvasAndReleasesItWhenSwitchingScenes()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        await Canvas.Locator("..").ScrollIntoViewIfNeededAsync();
        await Expect(Reading).ToContainTextAsync("frames/s");
        await Expect(Reading).ToContainTextAsync("ms/frame");
        await Expect(Reading).ToContainTextAsync("draws /");
        await Expect(Reading).ToContainTextAsync(" px");
        output.WriteLine($"Liquid glass Medium · {await Reading.InnerTextAsync()}");
        var width = await Canvas.EvaluateAsync<int>("canvas => canvas.width");
        await Lab.GetByRole(AriaRole.Combobox, new() { Name = "Comparison quality" }).SelectOptionAsync("High");
        await Expect(Reading).ToContainTextAsync("Collecting");
        await Expect(Reading).ToContainTextAsync("frames/s");
        output.WriteLine($"Liquid glass High · {await Reading.InnerTextAsync()}");
        Assert.True(await Canvas.EvaluateAsync<int>("canvas => canvas.width") > width);

        var source = Lab.GetByRole(AriaRole.Checkbox, new() { Name = "Supply shared canvas" });
        await source.UncheckAsync();
        await Expect(Reading).ToContainTextAsync("Unavailable");
        await source.CheckAsync();
        await Expect(Reading).ToContainTextAsync("frames/s");

        foreach (var scene in new[] { "Optical", "Particles", "Fluid", "Gallery" })
        {
            if (scene != "Optical")
            {
                await using var retired = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
                await Scene.SelectOptionAsync(scene);
                await Page.WaitForFunctionAsync("gl => gl.isContextLost()", retired);
            }
            await Canvas.Locator("..").ScrollIntoViewIfNeededAsync();
            await Expect(Canvas).ToBeVisibleAsync();
            if (scene == "Gallery")
            {
                await Lab.GetByRole(AriaRole.Button, new() { Name = "Next item" }).PressAsync("Enter");
            }

            await using var fallbackContext = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
            await Lab.GetByRole(AriaRole.Button, new() { Name = "Show fallback" }).PressAsync("Enter");
            await Expect(Canvas).ToHaveCountAsync(0);
            await Expect(Reading).ToContainTextAsync("Unavailable");
            await Page.WaitForFunctionAsync("gl => gl.isContextLost()", fallbackContext);
            await Lab.GetByRole(AriaRole.Button, new() { Name = "Restore graphics" }).PressAsync("Enter");
            await Canvas.Locator("..").ScrollIntoViewIfNeededAsync();
            await Expect(Canvas).ToBeVisibleAsync();
            if (scene == "Gallery")
            {
                await Expect(Lab.GetByRole(AriaRole.Region, new() { Name = "Signal gallery" })
                    .GetByRole(AriaRole.Status)).ToContainTextAsync("Beacon");
            }

            if (scene == "Fluid")
            {
                await Expect(Reading).ToContainTextAsync("Idle");
                var bounds = (await Canvas.BoundingBoxAsync())!;
                await Page.Mouse.MoveAsync(bounds.X + bounds.Width * .35f, bounds.Y + bounds.Height * .48f);
                await Expect(Reading).ToContainTextAsync("frames/s");
                output.WriteLine($"Interactive fluid High · {await Reading.InnerTextAsync()}");
            }
        }

        await Lab.GetByText("Current scene source", new() { Exact = true }).ClickAsync();
        await Expect(Lab.Locator("pre[aria-label='Razor']")).ToContainTextAsync("BzsEffectQuality.High");
        await Expect(Lab.Locator("pre[aria-label='Razor']")).ToContainTextAsync("BzsGallery");
        await Expect(Lab.Locator("pre[aria-label='Razor']")).ToContainTextAsync("_currentId = \"beacon\"");
        var response = await Page.Context.APIRequest.GetAsync(new Uri(new Uri(server.Urls.Root()),
            (await Lab.GetByRole(AriaRole.Link, new() { Name = "Download rendering module" }).GetAttributeAsync("href"))!).AbsoluteUri);
        Assert.True(response.Ok);
        AssertNoUnexpectedBrowserErrors("graphics comparison measurements");
    }

    private ILocator Lab => Page.GetByRole(AriaRole.Region, new() { Name = "Graphics comparison", Exact = true });
    private ILocator Reading => Lab.GetByRole(AriaRole.Group, new() { Name = "Scene measurements" }).GetByRole(AriaRole.Status);
    private ILocator Scene => Lab.GetByRole(AriaRole.Combobox, new() { Name = "Graphics scene", Exact = true });
    private ILocator Canvas => Lab.Locator("canvas").Last;
    private ILocator FluidSurface => Lab.Locator("[data-background='Fluid']");

    private async Task StartControlledFluidSampleAsync()
    {
        await Page.SetViewportSizeAsync(1280, 1200);
        await Page.Clock.InstallAsync();
        await LoadAsync();
        await Scene.SelectOptionAsync("Fluid");
        await FluidSurface.ScrollIntoViewIfNeededAsync();
        await Expect(Reading).ToContainTextAsync("Idle · move the pointer");

        // Keep the clock jump short enough for the live Blazor connection.
        var pauseAt = await Page.EvaluateAsync<string>("new Date(Date.now() + 2000).toISOString()");
        await Page.Clock.PauseAtAsync(pauseAt);
        await Lab.GetByRole(AriaRole.Button, new() { Name = "Resample comparison" }).PressAsync("Enter");
        await Expect(Reading).ToHaveTextAsync("Collecting draw sample");
    }

    private Task ScheduleFluidDrawsAsync(int[] delays) => FluidSurface.Locator("canvas").EvaluateAsync(
        """
        (canvas, delays) => {
            for (const delay of delays) {
                setTimeout(() => {
                    const frame = new Event('bzs-optical-frame');
                    Object.defineProperty(frame, 'timeStamp', { value: performance.now() });
                    canvas.dispatchEvent(frame);
                }, delay);
            }
        }
        """, delays);

    private async Task LoadAsync()
    {
        var url = new Uri(new Uri(server.Urls.Root()), "labs/effects?culture=en-US");
        await Page.GotoAsync(url.AbsoluteUri);
        await Lab.GetByRole(AriaRole.Button, new() { Name = "Start comparison" }).ClickAsync();
        await Expect(Scene).ToBeEnabledAsync();
    }
}
