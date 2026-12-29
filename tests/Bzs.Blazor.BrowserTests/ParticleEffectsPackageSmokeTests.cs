using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed class ParticleEffectsPackageSmokeTests : BrowserGatePageTest
{
    private static Uri BaseUri => new(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
    private ILocator Canvas => Page.Locator("#particle-smoke-canvas");
    private ILocator Preview => Page.GetByRole(AriaRole.Region, new() { Name = "Particle preview" });
    private ILocator Text => Page.GetByRole(AriaRole.Textbox, new() { Name = "Particle text" });
    private ILocator Presentation => Page.GetByRole(AriaRole.Combobox, new() { Name = "Particle presentation" });
    private ILocator Amount => Page.GetByRole(AriaRole.Slider, new() { Name = "Particle amount" });
    private ILocator Speed => Page.GetByRole(AriaRole.Slider, new() { Name = "Particle speed" });
    private ILocator Quality => Page.GetByRole(AriaRole.Combobox, new() { Name = "Particle quality" });

    [CombinedPackageFact]
    public async Task StaticCreativeSurfacesKeepTextAndForegroundWithoutLoadingGraphics()
    {
        BeginBrowserGateTest();
        var requests = new ConcurrentQueue<Uri>();
        Page.Request += (_, request) => requests.Enqueue(new Uri(request.Url));
        await Page.GotoAsync(new Uri(BaseUri, "particle-static-smoke").AbsoluteUri);
        await Expect(Page.GetByText("Polar light", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByText("Still illustration of the particle field")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Still illustration of the lens")).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Particle title" }).FillAsync("Stars");
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Lens title" }).FillAsync("Glass");
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.StartsWith("/_content/Bzs.Blazor.Effects/", StringComparison.Ordinal));
        AssertNoUnexpectedBrowserErrors();
    }

    [CombinedPackageFact]
    public async Task OneSceneRepaintsAllThreePresentationsAndKeepsTextAndForegroundUsable()
    {
        BeginBrowserGateTest();
        await OpenAsync();
        await Expect(Canvas).ToBeVisibleAsync();
        var previous = await ReadFrameAsync();

        foreach (var presentation in new[] { "Particles", "Stars", "Text" })
        {
            await Presentation.SelectOptionAsync(presentation);
            if (presentation != "Particles") await WaitForNewFrameAsync(previous);

            var dense = await ReadFrameAsync();
            await Amount.FillAsync("160");
            await WaitForNewFrameAsync(dense);
            var sparse = await ParticleInkAsync();
            await Amount.FillAsync("1000");
            await WaitForInkAsync(sparse[0]);

            var still = await ReadFrameAsync();
            await Speed.FillAsync("1");
            await WaitForNewFrameAsync(still);
            await Speed.FillAsync("0");
            await WaitUntilSettledAsync();
            previous = await ReadFrameAsync();
        }

        var wide = await ParticleInkAsync();
        await Text.FillAsync("I");
        await WaitForNewFrameAsync(previous);
        Assert.Contains("paragraph: I", await Preview.AriaSnapshotAsync());
        Assert.True((await ParticleInkAsync())[1] < wide[1] * .55, "The long silhouette should disappear when the text changes.");

        var originalWidth = await Canvas.EvaluateAsync<int>("canvas => canvas.width");
        await Page.SetViewportSizeAsync(680, 760);
        await Page.WaitForFunctionAsync("width => document.getElementById('particle-smoke-canvas').width < width", originalWidth);
        var compactWidth = await Canvas.EvaluateAsync<int>("canvas => canvas.width");
        await Quality.SelectOptionAsync("High");
        await Page.WaitForFunctionAsync("width => document.getElementById('particle-smoke-canvas').width > width", compactWidth);
        await Preview.GetByRole(AriaRole.Button, new() { Name = "Keep working" }).PressAsync("Enter");
        await Expect(Preview.GetByText("Action count: 1", new() { Exact = true })).ToBeVisibleAsync();

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(Canvas).ToBeHiddenAsync();
        await Expect(Preview.GetByText("I", new() { Exact = true })).ToBeVisibleAsync();
        var fallbackContrast = await CreativeSurfaceContrast.MeasureAsync(Preview, "p");
        Assert.True(fallbackContrast >= 4.5, $"Particle text fallback contrast was {fallbackContrast:F2}:1.");
        Assert.Equal(0, await Canvas.EvaluateAsync<int>("canvas => canvas.width"));
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await Expect(Canvas).ToBeVisibleAsync();
        Assert.Contains("paragraph: I", await Preview.AriaSnapshotAsync());
        AssertNoUnexpectedBrowserErrors();
    }

    [CombinedPackageFact]
    public async Task ParticleTextPreservesLowercaseGlyphsAndReducedMotionLabel()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1100, 760);
        await OpenAsync();
        await Presentation.SelectOptionAsync("Text");

        foreach (var (supplied, truncated) in new[] { ("Glass", "Gla"), ("Signals", "Signal"), ("s", "") })
        {
            var truncatedWidth = 0;
            if (truncated.Length > 0)
            {
                await Text.FillAsync(truncated);
                await Expect(Canvas).ToBeVisibleAsync();
                await WaitUntilSettledAsync();
                truncatedWidth = (await ParticleInkAsync())[1];
            }

            await Text.FillAsync(supplied);
            var label = Preview.GetByText(supplied, new() { Exact = true });
            await Expect(label).ToBeAttachedAsync();
            await Expect(Canvas).ToBeVisibleAsync();
            await WaitUntilSettledAsync();
            var suppliedInk = await ParticleInkAsync();
            Assert.True(suppliedInk[1] > truncatedWidth,
                $"The silhouette for '{supplied}' should be wider than '{truncated}'.");
            Assert.Contains($"paragraph: {supplied}", await Preview.AriaSnapshotAsync());

            await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
            await Expect(Canvas).ToBeHiddenAsync();
            await Expect(label).ToBeVisibleAsync();
            await Expect(label).ToHaveCSSAsync("clip-path", "none");
            await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        }

        // A nonblank zero-width space has no glyph mask, so the plain label must stay available.
        await Text.FillAsync("\u200B");
        await Expect(Canvas).ToBeHiddenAsync();
        await Expect(Preview.GetByRole(AriaRole.Status)).ToContainTextAsync(new Regex("plain text|普通文字"));
        AssertNoUnexpectedBrowserErrors();
    }

    [CombinedPackageFact]
    public async Task UnavailableGraphicsKeepTextAndActionsAndNavigationReleasesTheRenderer()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync("""
            window.particleGraphics = false;
            const getContext = HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext = function (type, ...options) {
                if (this.id === 'particle-smoke-canvas' && type === 'webgl2' && !particleGraphics) return null;
                return getContext.call(this, type, ...options);
            };
            """);
        await OpenAsync();
        await Presentation.SelectOptionAsync("Text");
        await Expect(Preview.GetByText("ORBIT", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Preview.GetByRole(AriaRole.Status)).ToContainTextAsync(new Regex("WebGL 2 is unavailable|WebGL 2 不可用"));
        await Preview.GetByRole(AriaRole.Button, new() { Name = "Keep working" }).ClickAsync();
        await Expect(Preview.GetByText("Action count: 1", new() { Exact = true })).ToBeVisibleAsync();

        await Page.EvaluateAsync("() => { window.particleGraphics = true; }");
        await Quality.SelectOptionAsync("Low");
        await Expect(Canvas).ToBeVisibleAsync();
        await using var context = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Plain package page" }).ClickAsync();
        await Expect(Preview).ToHaveCountAsync(0);
        Assert.True(await context.EvaluateAsync<bool>("graphics => graphics.isContextLost()"));

        await Page.GoBackAsync();
        await Expect(Presentation).ToBeEnabledAsync();
        await Expect(Canvas).ToBeAttachedAsync();
        await Page.EvaluateAsync("() => { window.particleGraphics = true; }");
        await Quality.SelectOptionAsync("High");
        await Expect(Canvas).ToBeVisibleAsync();
        Assert.False(await Canvas.EvaluateAsync<bool>("canvas => canvas.getContext('webgl2').isContextLost()"));
        AssertNoUnexpectedBrowserErrors();
    }

    private async Task OpenAsync()
    {
        await Page.GotoAsync(new Uri(BaseUri, "particle-smoke").AbsoluteUri);
        await Expect(Presentation).ToBeEnabledAsync();
    }

    private Task<string> ReadFrameAsync() => Canvas.EvaluateAsync<string>("canvas => canvas.toDataURL()");

    private Task WaitForNewFrameAsync(string previous) => Page.WaitForFunctionAsync("""
        previous => {
            const canvas = document.getElementById('particle-smoke-canvas');
            return canvas?.width && canvas.toDataURL() !== previous;
        }
        """, previous, new() { Timeout = 5_000 });

    private Task<int[]> ParticleInkAsync() => Canvas.EvaluateAsync<int[]>("canvas => { " + InkProbe + " return ink(canvas); }");

    private Task WaitForInkAsync(int previous) => Page.WaitForFunctionAsync("previous => { " + InkProbe + """
        const canvas = document.getElementById('particle-smoke-canvas');
        return canvas?.width && ink(canvas)[0] > previous * 1.25;
        }
        """, previous, new() { Timeout = 5_000 });

    private Task WaitUntilSettledAsync() => Canvas.EvaluateAsync("""
        canvas => new Promise((resolve, reject) => {
            const timeout = setTimeout(() => {
                cancelAnimationFrame(request);
                reject(new Error('The particle scene did not settle.'));
            }, 10000);
            let previous = canvas.toDataURL(), stable = 0;
            const check = () => {
                const frame = canvas.toDataURL();
                stable = frame === previous ? stable + 1 : 0;
                previous = frame;
                if (stable >= 6) {
                    clearTimeout(timeout);
                    resolve();
                } else {
                    request = requestAnimationFrame(check);
                }
            };
            let request = requestAnimationFrame(check);
        })
        """);

    private const string InkProbe = """
        function ink(canvas) {
            const copy = document.createElement('canvas');
            copy.width = canvas.width;
            copy.height = canvas.height;
            const context = copy.getContext('2d');
            context.drawImage(canvas, 0, 0);
            const {data} = context.getImageData(0, 0, copy.width, copy.height);
            let lit = 0, left = copy.width, right = 0;
            for (let i = 0; i < data.length; i += 4) {
                if (data[i + 1] < 105) continue;
                const x = (i / 4) % copy.width;
                lit++;
                left = Math.min(left, x);
                right = Math.max(right, x);
            }
            return [lit, right - left];
        }
        """;

    private sealed class CombinedPackageFactAttribute : FactAttribute
    {
        public CombinedPackageFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "combined")
            {
                Skip = "Run with the combined Effects package consumer.";
            }
        }
    }
}
