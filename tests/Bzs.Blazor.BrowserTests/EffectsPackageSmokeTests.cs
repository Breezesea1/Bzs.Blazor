using System.Collections.Concurrent;
using System.IO.Compression;
using System.Text.Json;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed class EffectsPackageSmokeTests : BrowserGatePageTest
{
    private const string EffectsPath = "/_content/Bzs.Blazor.Effects/";
    private static Uri BaseUri => new(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);

    [PackageConsumerFact("core")]
    public async Task CoreOnlyConsumerRunsWithoutRequestingEffectsOrExternalAssets()
    {
        BeginBrowserGateTest();
        var requests = ObserveRequests();
        await Page.GotoAsync(new Uri(BaseUri, "wasm-smoke").AbsoluteUri);
        await Expect(Page.GetByText("Interactive package ready", new() { Exact = true })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Searchbox, new() { Name = "Package search" }).FillAsync("local packages");
        await Expect(Page.GetByText("local packages", new() { Exact = true })).ToBeVisibleAsync();
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.Contains("Bzs.Blazor.Effects", StringComparison.Ordinal));
        AssertLocalRequests(requests);
        AssertNoUnexpectedBrowserErrors();
    }

    [PackageConsumerFact("combined")]
    public async Task ExportedGraphicsRenderTheEditedSceneWithLocalAssets()
    {
        BeginBrowserGateTest();
        var requests = ObserveRequests();
        await Page.SetViewportSizeAsync(800, 720);
        using var export = await OpenExportAsync("effects");
        var settings = export.RootElement;
        Assert.Equal("Waves", settings.GetProperty("background").GetString());
        Assert.Equal("High", settings.GetProperty("quality").GetString());
        Assert.Equal("Dark", settings.GetProperty("mode").GetString());
        Assert.Equal(.45, settings.GetProperty("intensity").GetDouble());
        var canvas = Page.Locator("#effects-export-canvas");
        var fallback = Page.GetByText("Static background", new() { Exact = true });
        var foreground = Page.GetByRole(AriaRole.Heading, new() { Name = "Signal studio" });
        await Expect(canvas).ToBeVisibleAsync();
        await Expect(foreground).ToBeVisibleAsync();
        await Expect(Page.GetByText("Tune the scene for the next transmission.")).ToBeVisibleAsync();
        await Expect(fallback).ToBeHiddenAsync();
        await Expect(canvas).ToHaveCSSAsync("color-scheme", settings.GetProperty("mode").GetString()!.ToLowerInvariant());

        var frame = await canvas.EvaluateAsync<JsonElement>("""
            canvas => {
                const gl = canvas.getContext('webgl2');
                const program = gl.getParameter(gl.CURRENT_PROGRAM);
                const uniform = gl.getUniformLocation(program, 'u_intensity');
                const width = gl.drawingBufferWidth;
                const height = gl.drawingBufferHeight;
                const bands = [.25, .75].map(column => {
                    const pixels = new Uint8Array(4 * height);
                    gl.readPixels(Math.floor(width * column), 0, 1, height, gl.RGBA, gl.UNSIGNED_BYTE, pixels);
                    const green = pixels.filter((_, index) => index % 4 === 1);
                    const low = Math.min(...green);
                    const high = Math.max(...green);
                    const threshold = low + .2 * (high - low);
                    return green.filter((value, index) =>
                        value > threshold && (index === 0 || green[index - 1] <= threshold)).length;
                });
                return {
                    intensity: gl.getUniform(program, uniform),
                    resolutionScale: width / (canvas.clientWidth * devicePixelRatio),
                    waveBands: bands
                };
            }
            """);
        Assert.Equal(settings.GetProperty("intensity").GetDouble(), frame.GetProperty("intensity").GetDouble(), precision: 6);
        Assert.InRange(frame.GetProperty("resolutionScale").GetDouble(), 1.74, 1.76); // High at this viewport.
        // Waves draws recurring bright crests down the canvas at both sample columns.
        Assert.All(frame.GetProperty("waveBands").EnumerateArray(), bands => Assert.InRange(bands.GetInt32(), 6, 8));

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(fallback).ToBeVisibleAsync();
        await Expect(canvas).ToBeHiddenAsync();
        await Expect(foreground).ToBeVisibleAsync();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await Expect(canvas).ToBeVisibleAsync();
        await Expect(fallback).ToBeHiddenAsync();

        Assert.Contains(requests, uri => uri.AbsolutePath.StartsWith(EffectsPath, StringComparison.Ordinal)
            && uri.AbsolutePath.Contains("BzsShaderSurface", StringComparison.Ordinal));
        AssertLocalRequests(requests);
        AssertNoUnexpectedBrowserErrors();
    }

    [PackageConsumerFact("combined")]
    public async Task ExportedInteractiveSceneRetainsItsSettingsAndRespondsToKeyboardCommands()
    {
        BeginBrowserGateTest();
        var requests = ObserveRequests();
        using var export = await OpenExportAsync("interactive");
        var settings = export.RootElement;
        Assert.Equal("Roll", settings.GetProperty("textTreatment").GetString());
        Assert.Equal("Shape", settings.GetProperty("transition").GetString());
        Assert.Equal(680, settings.GetProperty("durationMs").GetInt32());
        Assert.Equal(35, settings.GetProperty("voiceLevel").GetInt32());
        var navigation = Page.GetByRole(AriaRole.Navigation, new() { Name = "Signal stations" });
        await Expect(navigation.GetByRole(AriaRole.Button, new() { Name = "Library" }))
            .ToHaveAttributeAsync("aria-current", "page");
        await Expect(Page.GetByText("The receiver detects voice activity.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByText("12", new() { Exact = true }).First).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Replay preview" }).PressAsync("Enter");
        await Expect(Page.GetByText("13", new() { Exact = true }).First).ToBeVisibleAsync();
        await navigation.GetByRole(AriaRole.Button, new() { Name = "Studio" }).PressAsync("Enter");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Studio", Exact = true })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Send signal" }).PressAsync("Enter");
        await Expect(Page.GetByText("Signal sent.", new() { Exact = true })).ToBeVisibleAsync();
        AssertLocalRequests(requests);
        AssertNoUnexpectedBrowserErrors();
    }

    [PackageConsumerFact("combined")]
    public async Task ExportedOpticalStageKeepsItsSharedSourceAlignedThroughScrollAndReducedMotion()
    {
        BeginBrowserGateTest();
        var requests = ObserveRequests();
        await Page.SetViewportSizeAsync(960, 360);
        await OpenExportPageAsync("optical");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Optical export" })).ToBeVisibleAsync();
        var source = Page.Locator("#bzs-graphics-comparison-source");
        var lens = Page.Locator("canvas:not(#bzs-graphics-comparison-source)");
        var fallback = Page.GetByText("Static scene", new() { Exact = true });
        await Expect(source).ToBeVisibleAsync();
        await Expect(lens).ToBeVisibleAsync();
        await Expect(fallback).ToBeHiddenAsync();

        var before = await AssertAlignedAsync();
        await Page.Mouse.MoveAsync(before.X + before.Width / 2, before.Y + before.Height / 2);
        await Page.Mouse.WheelAsync(0, 100);
        await Page.WaitForFunctionAsync("() => window.scrollY > 0");
        var after = await AssertAlignedAsync();
        Assert.True(after.Y < before.Y);
        await Page.EvaluateAsync("""
            () => {
                window.exportDraws = [0, 0];
                document.querySelectorAll('canvas').forEach((canvas, index) => {
                    canvas.addEventListener('bzs-optical-frame', () => window.exportDraws[index]++);
                });
            }
            """);
        await Page.WaitForFunctionAsync("() => window.exportDraws.every(count => count >= 2)");
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(fallback).ToBeVisibleAsync();
        await Expect(source).ToBeHiddenAsync();
        await Expect(lens).ToBeHiddenAsync();
        var settled = await Page.EvaluateAsync<int[]>("() => window.exportDraws");
        await Page.EvaluateAsync("""
            async () => {
                for (let frame = 0; frame < 12; ++frame)
                    await new Promise(requestAnimationFrame);
            }
            """);
        Assert.Equal(settled, await Page.EvaluateAsync<int[]>("() => window.exportDraws"));
        Assert.Contains(requests, uri => uri.AbsolutePath == "/optical-stage.css");
        AssertLocalRequests(requests);
        AssertNoUnexpectedBrowserErrors();

        async Task<LocatorBoundingBoxResult> AssertAlignedAsync()
        {
            var background = await source.BoundingBoxAsync();
            var foreground = await lens.BoundingBoxAsync();
            Assert.NotNull(background);
            Assert.NotNull(foreground);
            Assert.InRange(foreground.Width / foreground.Height, 1.77f, 1.79f);
            Assert.InRange(Math.Abs(foreground.X - background.X), 0, 1);
            Assert.InRange(Math.Abs(foreground.Y - background.Y), 0, 1);
            Assert.InRange(Math.Abs(foreground.Width - background.Width), 0, 1);
            Assert.InRange(Math.Abs(foreground.Height - background.Height), 0, 1);
            Assert.True(await lens.EvaluateAsync<bool>("""
                canvas => {
                    const box = canvas.getBoundingClientRect();
                    const target = document.elementFromPoint(box.x + box.width / 2, box.y + box.height / 2);
                    return canvas.parentElement.contains(target) && target !== canvas;
                }
                """));
            return foreground;
        }
    }

    private async Task<Uri> OpenExportPageAsync(string name)
    {
        var url = new Uri(BaseUri, $"exports/{name}");
        var response = await Page.GotoAsync(url.AbsoluteUri);
        Assert.True(response?.Ok == true, $"Could not load {url}");
        var policies = await response!.HeaderValueAsync("content-security-policy");
        Assert.NotNull(policies);
        var stylePolicy = Assert.Single(policies.Split([',', ';'], StringSplitOptions.TrimEntries),
            value => value.StartsWith("style-src ", StringComparison.Ordinal));
        Assert.Equal("style-src 'self'", stylePolicy);
        await Expect(Page.GetByText("Exports interactive", new() { Exact = true })).ToBeVisibleAsync();
        return url;
    }

    private async Task<JsonDocument> OpenExportAsync(string name)
    {
        var url = await OpenExportPageAsync(name);
        var document = await Page.APIRequest.GetAsync(url.AbsoluteUri + ".json");
        Assert.True(document.Ok);
        return JsonDocument.Parse(await document.BodyAsync());
    }

    [PackageConsumerFact("combined")]
    public async Task GalleryReferenceActivatesPackagedGraphicsAndKeepsKeyboardNavigationWithReducedMotion()
    {
        BeginBrowserGateTest();
        var requests = ObserveRequests();
        const string galleryModule = "Components/Gallery/BzsGallery.razor.js";
        const string shaderModule = "Components/Graphics/BzsShaderSurface.razor.js";
        var galleryResponse = WaitForEffectAssetAsync(galleryModule);
        var shaderResponse = WaitForEffectAssetAsync(shaderModule);
        await OpenExportPageAsync("gallery");
        var gallery = Page.GetByRole(AriaRole.Region, new() { Name = "风景集" });
        var position = gallery.GetByRole(AriaRole.Status);
        var canvas = Page.Locator("canvas");
        await Expect(position).ToContainTextAsync("高山湖泊");
        await Expect(canvas).ToBeVisibleAsync();
        await AssertMatchesPackagedAssetAsync(await galleryResponse, galleryModule);
        await AssertMatchesPackagedAssetAsync(await shaderResponse, shaderModule);

        var next = gallery.GetByRole(AriaRole.Button, new() { Name = "下一项" });
        await next.PressAsync("Enter");
        await Expect(position).ToContainTextAsync("海岸悬崖");
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(canvas).ToBeHiddenAsync();
        await next.PressAsync("Enter");
        await Expect(position).ToContainTextAsync("沙漠沙丘");
        await Expect(next).ToBeFocusedAsync();
        AssertLocalRequests(requests);
        AssertNoUnexpectedBrowserErrors();
    }

    [PackageConsumerTheory]
    [InlineData("server")]
    [InlineData("wasm")]
    [InlineData("auto")]
    public async Task OptionalHaloLoadsLocalResourcesOnFirstUse(string runtime)
    {
        BeginBrowserGateTest(runtime);
        var requests = ObserveRequests();
        await Page.GotoAsync(new Uri(BaseUri, $"effects-{runtime}-smoke").AbsoluteUri);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Optional Effects" })).ToBeVisibleAsync();
        var addHalo = Page.GetByRole(AriaRole.Button, new() { Name = "Add halo" });
        await Expect(addHalo).ToBeEnabledAsync();
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.StartsWith(EffectsPath, StringComparison.Ordinal));

        var stylesheet = WaitForEffectAssetAsync("halo.css");
        var module = WaitForEffectAssetAsync("Components/Halo/BzsHalo.razor.js");
        await addHalo.ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Remove halo" })).ToBeVisibleAsync();
        await AssertMatchesPackagedAssetAsync(await stylesheet, "halo.css");
        await AssertMatchesPackagedAssetAsync(await module, "Components/Halo/BzsHalo.razor.js");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Save card" }).PressAsync("Enter");
        await Expect(Page.GetByRole(AriaRole.Status)).ToHaveTextAsync("Save count is 1");
        AssertLocalRequests(requests);
        AssertNoUnexpectedBrowserErrors();
    }

    [PackageConsumerFact("combined")]
    public async Task MissingOptionalHaloStylesheetLeavesTheCardUsable()
    {
        BeginBrowserGateTest();
        var requests = ObserveRequests();
        const string failureHeader = "x-test-optional-asset-failure";
        await Page.RouteAsync("**/_content/Bzs.Blazor.Effects/halo*.css", route => route.FulfillAsync(new()
        {
            Status = 404,
            Headers = new Dictionary<string, string> { [failureHeader] = "halo.css" },
        }));
        await Page.GotoAsync(new Uri(BaseUri, "effects-server-smoke").AbsoluteUri);
        var addHalo = Page.GetByRole(AriaRole.Button, new() { Name = "Add halo" });
        await Expect(addHalo).ToBeEnabledAsync();
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.StartsWith(EffectsPath, StringComparison.Ordinal));

        var stylesheet = WaitForEffectAssetAsync("halo.css");
        await addHalo.ClickAsync();
        var failedAsset = await stylesheet;
        Assert.Equal(404, failedAsset.Status);
        Assert.Equal("halo.css", await failedAsset.HeaderValueAsync(failureHeader));

        var card = Page.GetByRole(AriaRole.Region, new() { Name = "Card example" });
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Remove halo" })).ToBeVisibleAsync();
        await Expect(card.GetByRole(AriaRole.Heading, new() { Name = "Halo card" })).ToBeVisibleAsync();
        await Expect(card.GetByRole(AriaRole.Status)).ToHaveTextAsync("Save count is 0");
        var save = card.GetByRole(AriaRole.Button, new() { Name = "Save card" });
        await save.PressAsync("Enter");
        await Expect(card.GetByRole(AriaRole.Status)).ToHaveTextAsync("Save count is 1");
        AssertLocalRequests(requests);
    }

    [PackageConsumerFact("combined")]
    public async Task HaloStopsUpdatingWhenRemovedAndWorksAfterReturning()
    {
        BeginBrowserGateTest();
        var effectUri = new Uri(BaseUri, "effects-server-smoke").AbsoluteUri;
        await Page.GotoAsync(effectUri);
        var card = Page.GetByRole(AriaRole.Region, new() { Name = "Card example" });
        var addHalo = Page.GetByRole(AriaRole.Button, new() { Name = "Add halo" });
        var removeHalo = Page.GetByRole(AriaRole.Button, new() { Name = "Remove halo" });
        await addHalo.ClickAsync();
        await Expect(removeHalo).ToBeVisibleAsync();
        await AssertPointerResponseAsync(card, followsPointer: true);

        await using var removedHalo = (await card.ElementHandleAsync())!;
        await removeHalo.ClickAsync();
        await Expect(addHalo).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("""
            () => !Array.from(document.styleSheets).some(sheet =>
                sheet.href?.includes('/_content/Bzs.Blazor.Effects/'))
            """);
        Assert.False(await removedHalo.EvaluateAsync<bool>("halo => halo.isConnected"));
        Assert.Equal(0, await removedHalo.EvaluateAsync<int>("""
            halo => {
                const readBounds = halo.getBoundingClientRect.bind(halo);
                let layoutReads = 0;
                halo.getBoundingClientRect = () => {
                    layoutReads++;
                    return readBounds();
                };
                halo.dispatchEvent(new PointerEvent('pointermove', { pointerType: 'mouse', clientX: 4, clientY: 4 }));
                return layoutReads;
            }
            """));

        await addHalo.ClickAsync();
        await Expect(removeHalo).ToBeVisibleAsync();
        await AssertPointerResponseAsync(card, followsPointer: true);
        await Page.GetByRole(AriaRole.Link, new() { Name = "Plain package page" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Static SSR package smoke" })).ToBeVisibleAsync();
        await Page.GoBackAsync();
        await addHalo.ClickAsync();
        await Expect(removeHalo).ToBeVisibleAsync();
        await AssertPointerResponseAsync(card, followsPointer: true);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await AssertPointerResponseAsync(card, followsPointer: false);
        AssertNoUnexpectedBrowserErrors();
    }

    [PackageConsumerFact("combined")]
    public async Task StaticHaloKeepsCardContentAndOmitsThePointerModule()
    {
        BeginBrowserGateTest();
        var requests = ObserveRequests();
        var stylesheet = WaitForEffectAssetAsync("halo.css");
        await Page.GotoAsync(new Uri(BaseUri, "effects-static-smoke").AbsoluteUri);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Static halo card" })).ToBeVisibleAsync();
        await AssertMatchesPackagedAssetAsync(await stylesheet, "halo.css");
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.StartsWith(EffectsPath, StringComparison.Ordinal)
            && uri.AbsolutePath.EndsWith(".js", StringComparison.Ordinal));
        AssertLocalRequests(requests);
        AssertNoUnexpectedBrowserErrors();
    }

    private async Task AssertPointerResponseAsync(ILocator card, bool followsPointer)
    {
        await Expect(card).ToBeVisibleAsync();
        await Expect(card).ToHaveCSSAsync("display", "block");
        await card.EvaluateAsync("halo => customElements.whenDefined(halo.localName)");
        var bounds = (await card.BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(bounds.X + 6, bounds.Y + 5);
        var first = await card.ScreenshotAsync();
        await Page.Mouse.MoveAsync(bounds.X + bounds.Width - 6, bounds.Y + 5);
        var second = await card.ScreenshotAsync();
        Assert.Equal(followsPointer, !first.AsSpan().SequenceEqual(second));
    }

    private ConcurrentQueue<Uri> ObserveRequests()
    {
        var requests = new ConcurrentQueue<Uri>();
        Page.Request += (_, request) => requests.Enqueue(new Uri(request.Url));
        return requests;
    }

    private Task<IResponse> WaitForEffectAssetAsync(string asset)
    {
        var logicalPath = EffectsPath + asset;
        var extension = logicalPath.IndexOf('.', logicalPath.LastIndexOf('/') + 1);
        var fingerprintPrefix = logicalPath[..(extension + 1)];
        var extensionSuffix = logicalPath[extension..];
        return Page.WaitForResponseAsync(response =>
        {
            var path = new Uri(response.Url).AbsolutePath;
            return path == logicalPath || (path.StartsWith(fingerprintPrefix, StringComparison.Ordinal)
                && path.EndsWith(extensionSuffix, StringComparison.Ordinal));
        });
    }

    private static void AssertLocalRequests(IEnumerable<Uri> requests) =>
        Assert.All(requests, uri => Assert.Equal(BaseUri.Authority, uri.Authority));

    private static async Task AssertMatchesPackagedAssetAsync(IResponse response, string asset)
    {
        Assert.True(response.Ok, $"{response.Status} {response.Url}");
        using var package = ZipFile.OpenRead(Environment.GetEnvironmentVariable("BZS_PACKAGE_PATH")!);
        var entry = package.GetEntry($"staticwebassets/{asset}");
        Assert.NotNull(entry);
        await using var source = entry.Open();
        using var expected = new MemoryStream();
        await source.CopyToAsync(expected);
        var actual = await response.BodyAsync();
        Assert.True(expected.ToArray().AsSpan().SequenceEqual(actual), $"{asset} differs from the packed asset.");
    }

    private sealed class PackageConsumerFactAttribute : FactAttribute
    {
        public PackageConsumerFactAttribute(string packageCombination)
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != packageCombination)
            {
                Skip = "Run with the matching package-only consumer in scripts/verify-release.ps1.";
            }
        }
    }

    private sealed class PackageConsumerTheoryAttribute : TheoryAttribute
    {
        public PackageConsumerTheoryAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "combined")
            {
                Skip = "Run with the combined package-only consumer in scripts/verify-release.ps1.";
            }
        }
    }
}
