using System.Text.Json;
using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class GraphicsCostTests
{
    [GraphicsCostFact]
    public async Task ComparisonMatchesBrowserDrawCadenceAndReleasesGraphics()
    {
        await RunAsync(async (page, traffic) =>
        {
            await OpenAsync(page, DemoCatalogDestinations.EffectsLab);
            var lab = new ComparisonLab(page);
            await lab.StartAsync();
            await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
            await ExpectDrawReadingAsync(lab);

            for (var run = 1; run <= Repetitions; run++)
            {
                foreach (var quality in run % 2 == 0 ? new[] { "High", "Medium" } : new[] { "Medium", "High" })
                {
                    await lab.Quality.SelectOptionAsync(quality);
                    await lab.ShowCanvasAsync();
                    await ExpectDrawReadingAsync(lab);
                    var renderer = await RendererIdAsync(lab.Canvas);
                    await Button(lab.Region, "Resample comparison").DispatchEventAsync("click");
                    await Assertions.Expect(lab.Reading).ToContainTextAsync("Collecting");
                    var sample = await SampleAsync(page, traffic, $"lens-{quality}-{run}");
                    await ExpectDrawReadingAsync(lab);
                    var drawStats = sample.Browser.GetProperty("renderers").GetProperty(renderer.ToString());
                    var reading = await lab.Reading.InnerTextAsync();
                    output.WriteLine($"graphics-cost comparison {JsonSerializer.Serialize(new { sample.Label, renderer, reading, drawStats })}");
                    Assert.True(ReadInt(drawStats, "count") > 4, sample.Label);
                }
            }

            var mounted = await SnapshotAsync(page, "comparison-mounted");
            Assert.Equal(2, ComparisonContextCount(mounted));
            var supply = lab.Region.GetByRole(AriaRole.Checkbox, new() { Name = "Supply shared canvas" });
            await supply.UncheckAsync();
            await Assertions.Expect(lab.Reading).ToContainTextAsync("Unavailable");
            await SnapshotAsync(page, "comparison-source-removed");
            await supply.CheckAsync();
            await lab.ShowCanvasAsync();
            await ExpectDrawReadingAsync(lab);

            var cdp = await page.Context.NewCDPSessionAsync(page);
            try
            {
                for (var run = 1; run <= 3; run++)
                {
                    await CompleteSceneCycleAsync(page, traffic, lab, run);
                    await CaptureHeapAsync(cdp, $"comparison-active-{run}");
                    var active = await SnapshotAsync(page, $"gallery-active-{run}");
                    await PageLink(page, "Releases").ClickAsync();
                    await Assertions.Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Release announcements", Exact = true }))
                        .ToBeVisibleAsync();
                    await Assertions.Expect(lab.Region).ToHaveCountAsync(0);
                    await page.WaitForFunctionAsync("() => window.graphicsCost.snapshot().liveContexts === 0");
                    var released = await SnapshotAsync(page, $"comparison-left-{run}");
                    await CaptureHeapAsync(cdp, $"comparison-left-{run}");
                    Assert.Equal(active.GetProperty("timeOrigin").GetDouble(), released.GetProperty("timeOrigin").GetDouble());
                    Assert.Equal(0, ReadInt(released, "liveHandles"));
                    Assert.Equal(0, ReadInt(released, "bufferPixels"));
                    if (run == 3) break;
                    await PageLink(page, "Effects Lab").ClickAsync();
                    await lab.StartAsync();
                    await lab.Quality.SelectOptionAsync("High");
                    await Assertions.Expect(lab.Measurements).ToContainTextAsync("Liquid glass · High");
                }
            }
            finally
            {
                await cdp.DetachAsync();
            }
        });
    }

    private async Task CompleteSceneCycleAsync(IPage page, TrafficWatch traffic, ComparisonLab lab, int run)
    {
        await lab.SelectSceneAsync("Particles", "Star field");
        await ExpectDrawReadingAsync(lab);
        var particles = await SnapshotAsync(page, $"particles-{run}");
        Assert.Equal(1, ComparisonContextCount(particles));

        await lab.SelectSceneAsync("Fluid", "Interactive fluid");
        await Assertions.Expect(lab.Reading).ToContainTextAsync("Idle", new() { Timeout = 10_000 });
        var idle = await SampleAsync(page, traffic, $"fluid-idle-{run}");
        await SnapshotAsync(page, $"fluid-idle-{run}");
        var box = (await lab.Canvas.BoundingBoxAsync())!;
        var from = new LocatorBoundingBoxResult { X = box.X + box.Width * .2f, Y = box.Y + box.Height * .4f };
        var to = new LocatorBoundingBoxResult { X = box.X + box.Width * .8f, Y = box.Y + box.Height * .6f };
        var moving = await SampleAsync(page, traffic, $"fluid-moving-{run}", () => MoveBetweenAsync(page, from, to));
        await ExpectDrawReadingAsync(lab);
        output.WriteLine($"graphics-cost fluid reading {run}: {await lab.Reading.InnerTextAsync()}");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Assertions.Expect(lab.Reading).ToContainTextAsync("Paused");
        var off = await SampleAsync(page, traffic, $"fluid-reduced-{run}", () => MoveBetweenAsync(page, from, to));
        await SnapshotAsync(page, $"fluid-reduced-{run}");
        await page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        Assert.Equal(0, ReadInt(idle.Browser, "draws"));
        Assert.True(ReadInt(moving.Browser, "draws") > 4);
        Assert.Equal(0, ReadInt(off.Browser, "draws"));

        await lab.SelectSceneAsync("Gallery", "3D gallery");
        var gallery = lab.Region.GetByRole(AriaRole.Region, new() { Name = "Signal gallery" });
        var next = Button(gallery, "Next item");
        await next.PressAsync("Enter");
        await Assertions.Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Beacon");
        var renderer = await RendererIdAsync(lab.Canvas);
        var supported = await ChangeContextAsync(page, renderer, restore: false);
        output.WriteLine($"graphics-cost gallery cycle {run}, WEBGL_lose_context: {supported}");
        if (!supported) return;
        await Assertions.Expect(lab.Canvas).ToBeHiddenAsync();
        await Assertions.Expect(next).ToBeFocusedAsync();
        await Assertions.Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Beacon");
        var lost = await SnapshotAsync(page, $"gallery-lost-{run}");
        Assert.Equal(0, ComparisonContextCount(lost));
        Assert.True(await ChangeContextAsync(page, renderer, restore: true));
        await Assertions.Expect(lab.Canvas).ToBeVisibleAsync();
        await Assertions.Expect(gallery.GetByRole(AriaRole.Status)).ToContainTextAsync("Beacon");
    }

    private static Task<bool> ChangeContextAsync(IPage page, int renderer, bool restore) => page.EvaluateAsync<bool>(
        "([renderer, restore]) => window.graphicsCost.changeContext(renderer, restore)", new object[] { renderer, restore });

    private async Task CaptureHeapAsync(ICDPSession cdp, string label)
    {
        await cdp.SendAsync("HeapProfiler.collectGarbage");
        var heap = await cdp.SendAsync("Runtime.getHeapUsage");
        var dom = await cdp.SendAsync("Memory.getDOMCounters");
        output.WriteLine($"graphics-cost heap {JsonSerializer.Serialize(new { label, heap, dom })}");
    }

    private static ILocator PageLink(IPage page, string name) =>
        page.GetByRole(AriaRole.Link, new() { Name = name, Exact = true }).First;

    // Stop preview parks its renderer. Scene swaps are scoped to Graphics comparison, and leaving checks both labs.
    private static int ComparisonContextCount(JsonElement snapshot) => snapshot.GetProperty("renderers").EnumerateArray()
        .Count(renderer => renderer.GetProperty("live").GetBoolean()
            && renderer.GetProperty("canvasId").GetString() != "effects-lab-canvas");

    private static Task<int> RendererIdAsync(ILocator canvas) =>
        canvas.EvaluateAsync<int>("canvas => window.graphicsCost.rendererId(canvas)");

    private static Task ExpectDrawReadingAsync(ComparisonLab lab) =>
        Assertions.Expect(lab.Reading).ToContainTextAsync("frames/s", new() { Timeout = 10_000 });

    private async Task<JsonElement> SnapshotAsync(IPage page, string label)
    {
        var snapshot = await page.EvaluateAsync<JsonElement>("() => window.graphicsCost.snapshot()");
        output.WriteLine($"graphics-cost resources {JsonSerializer.Serialize(new { label, snapshot })}");
        return snapshot;
    }

    private sealed class ComparisonLab(IPage page)
    {
        public ILocator Region => page.GetByRole(AriaRole.Region, new() { Name = "Graphics comparison", Exact = true });
        public ILocator Quality => Select(Region, "Comparison quality");
        public ILocator Scene => Select(Region, "Graphics scene");
        public ILocator Canvas => Region.Locator("canvas").Last;
        public ILocator Measurements => Region.GetByRole(AriaRole.Group, new() { Name = "Scene measurements" });
        public ILocator Reading => Measurements.GetByRole(AriaRole.Status);

        public async Task StartAsync()
        {
            var stopPreview = Button(page, "Stop preview");
            await Assertions.Expect(stopPreview).ToBeEnabledAsync();
            await page.GetByRole(AriaRole.Region, new() { Name = "Live preview", Exact = true }).ScrollIntoViewIfNeededAsync();
            var previewCanvas = page.Locator("#effects-lab-canvas");
            await Assertions.Expect(previewCanvas).ToBeVisibleAsync();
            await stopPreview.PressAsync("Enter");
            await Assertions.Expect(Button(page, "Start preview")).ToBeVisibleAsync();
            await Assertions.Expect(previewCanvas).ToBeHiddenAsync();
            await Button(Region, "Start comparison").ClickAsync();
            await Assertions.Expect(Scene).ToBeEnabledAsync();
            await ShowCanvasAsync();
        }

        public async Task ShowCanvasAsync()
        {
            // Bring the stage into view before waiting for its visibility-dependent renderer.
            await Region.Locator("[data-comparison-target]").ScrollIntoViewIfNeededAsync();
            await Assertions.Expect(Canvas).ToBeVisibleAsync(new() { Timeout = 10_000 });
        }

        public async Task SelectSceneAsync(string value, string name)
        {
            await Scene.SelectOptionAsync(value);
            await Assertions.Expect(Measurements).ToContainTextAsync(name);
            await ShowCanvasAsync();
        }
    }
}
