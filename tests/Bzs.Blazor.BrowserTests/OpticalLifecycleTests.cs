using System.Text.Json;
using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class OpticalLifecycleTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task AnIdleSecondaryButtonUpdatesItsOpticalTintWhenItsIntentChanges()
    {
        BeginBrowserGateTest();
        var button = await OpenStandaloneButtonAsync();
        await button.EvaluateAsync("button => button.closest('[data-bzs-optical-scene]').dataset.bzsMotion = 'off'");
        await SetImageSourceAsync();
        var layer = button.Locator("canvas");
        await Expect(layer).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await WaitForPaintAsync();
        var neutral = await ReadCenterLineAsync(layer);

        // Change the same attribute BzsButton emits for its Color parameter.
        await button.EvaluateAsync("button => button.dataset.bzsColor = 'error'");
        await WaitForPaintAsync();
        var error = await ReadCenterLineAsync(layer);
        await Page.EvaluateAsync("() => window.dispatchEvent(new Event('resize'))");
        await WaitForPaintAsync();
        var remeasured = await ReadCenterLineAsync(layer);

        Assert.NotEqual(neutral, remeasured);
        Assert.Equal(remeasured, error);
        AssertNoUnexpectedBrowserErrors();
    }

    [Fact]
    public async Task AnIdleSecondaryButtonUpdatesItsOpticalTintOnFocusAndBlur()
    {
        BeginBrowserGateTest();
        var button = await OpenStandaloneButtonAsync();
        await button.EvaluateAsync(
            """
            button => {
                button.closest('[data-bzs-optical-scene]').dataset.bzsMotion = 'off';
                const sheet = new CSSStyleSheet();
                sheet.replaceSync('[data-testid="optical-lifecycle-scene"] button:focus { background-color: #1ee747; }');
                document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
            }
            """);
        await SetImageSourceAsync();
        var layer = button.Locator("canvas");
        await Expect(layer).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await WaitForPaintAsync();
        var unfocused = await ReadCenterLineAsync(layer);

        await button.FocusAsync();
        await WaitForPaintAsync();
        var focused = await ReadCenterLineAsync(layer);
        Assert.False(unfocused.SequenceEqual(focused), "The focus fill should be visible in the optical layer.");
        await button.EvaluateAsync("button => button.blur()");
        await WaitForPaintAsync();
        Assert.Equal(unfocused, await ReadCenterLineAsync(layer));
        AssertNoUnexpectedBrowserErrors();
    }

    [Theory]
    [InlineData("Slide", false)]
    [InlineData("Scale", true)]
    public async Task AnImageLoadedDuringAnEffectTracksTheButtonUntilItSettles(string kind, bool cancel)
    {
        BeginBrowserGateTest(kind);
        var probe = Path.Combine(RepositoryLayout.Root, "tests", "Bzs.Blazor.BrowserTests", "GraphicsCostProbe.js");
        await Page.AddInitScriptAsync(await File.ReadAllTextAsync(probe));
        var button = await OpenStandaloneButtonAsync();
        // The page-wide probe counts callbacks from both scenes. Finish Auto's
        // initial document style updates before measuring the effect's idle time.
        // The test image itself is still requested during the running animation.
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle, new() { Timeout = 60_000 });
        await button.EvaluateAsync(
            """
            async (button, kind) => {
                const effects = await import('./_content/Bzs.Blazor.Effects/Components/Composition/BzsEffect.razor.js');
                const effect = document.createElement('div');
                effect.className = 'bzs-effect';
                effect.innerHTML = `<bzs-effect-runtime hidden data-revision="1" data-motion="on">
                    <span data-duration="20000" data-delay="0" data-strength="1"></span>
                    </bzs-effect-runtime><div class="bzs-effect-content"></div>
                    <div class="bzs-effect-decoration" aria-hidden="true"></div>`;
                const runtime = effect.firstElementChild;
                const content = runtime.nextElementSibling;
                runtime.firstElementChild.dataset.kind = kind;
                button.replaceWith(effect);
                content.append(button);
                effects.synchronize(runtime, { invokeMethodAsync: () => Promise.resolve() });
                content.getAnimations()[0].currentTime = 4000;
            }
            """, kind);
        await SetImageSourceAsync();
        var layer = button.Locator("canvas");
        await Expect(layer).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await WaitForPaintAsync();
        var initial = await ReadCenterLineAsync(layer);

        await button.EvaluateAsync("button => button.parentElement.getAnimations()[0].currentTime = 11000");
        await WaitForPaintAsync();
        var moved = await ReadCenterLineAsync(layer);
        var moving = await Page.EvaluateAsync<JsonElement>("() => graphicsCost.sample('optical-moving', 120)");

        await button.EvaluateAsync(
            """
            (button, cancel) => {
                const animation = button.parentElement.getAnimations()[0];
                if (cancel) animation.cancel();
                else animation.finish();
            }
            """, cancel);
        await WaitForPaintAsync();
        var settled = await ReadCenterLineAsync(layer);
        await Page.EvaluateAsync("() => window.dispatchEvent(new Event('resize'))");
        await WaitForPaintAsync();
        var remeasured = await ReadCenterLineAsync(layer);

        Assert.False(initial.SequenceEqual(moved), $"{kind} must move the optical sampling position while running.");
        Assert.Equal(remeasured, settled);
        Assert.True(moving.GetProperty("draws").GetInt32() > 0);
        Assert.Equal(0, moving.GetProperty("textureUploads").GetInt32());

        await button.EvaluateAsync(
            """
            async button => {
                const runtime = button.parentElement.previousElementSibling;
                const effects = await import('./_content/Bzs.Blazor.Effects/Components/Composition/BzsEffect.razor.js');
                runtime.dataset.revision = '2';
                runtime.firstElementChild.dataset.delay = '10000';
                effects.synchronize(runtime, { invokeMethodAsync: () => Promise.resolve() });
            }
            """);
        await WaitForPaintAsync();
        var delayed = await ReadCenterLineAsync(layer);
        Assert.False(settled.SequenceEqual(delayed), $"{kind} replay must remeasure after applying the initial transform.");
        var waiting = await Page.EvaluateAsync<JsonElement>("() => graphicsCost.sample('optical-delayed', 120)");
        await button.EvaluateAsync("button => button.parentElement.getAnimations()[0].cancel()");
        // WAAPI dispatches the cancellation event on its animation update.
        await WaitForPaintAsync();
        await WaitForPaintAsync();
        Assert.Equal(settled, await ReadCenterLineAsync(layer));
        var idle = await Page.EvaluateAsync<JsonElement>("() => graphicsCost.sample('optical-idle', 120)");

        foreach (var sample in new[] { waiting, idle })
        {
            Assert.Equal(0, sample.GetProperty("pageFrameRequests").GetInt32());
            Assert.Equal(0, sample.GetProperty("draws").GetInt32());
            Assert.Equal(0, sample.GetProperty("textureUploads").GetInt32());
        }
        output.WriteLine($"{Browser.BrowserType.Name} {kind} measured during motion: {moving}");
        output.WriteLine($"{kind} measured during delay: {waiting}");
        output.WriteLine($"{kind} measured after cancellation: {idle}");
        AssertNoUnexpectedBrowserErrors();
    }

    [Fact]
    public async Task ACustomNavigationDrawerBackgroundSurvivesOpticalRenderingAndGpuLoss()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync(OpticalRecoveryTests.GraphicsProbe);
        var button = await OpenStandaloneButtonAsync();
        var original = Page.Locator("#demo-navigation-drawer[data-bzs-open='true']");
        await Expect(original).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await original.EvaluateAsync(
            """
            navigation => {
                const scene = document.querySelector('[data-testid="optical-lifecycle-scene"]');
                scene.dataset.bzsMotion = 'off';
                const content = scene.lastElementChild;
                content.style.paddingInlineStart = '300px';
                const drawer = navigation.cloneNode(true);
                drawer.id = 'optical-lifecycle-drawer';
                drawer.style.cssText = 'position:absolute; inset:0 auto 0 0; width:256px';
                drawer.style.setProperty('--bzs-navigation-drawer-width', '256px');
                drawer.style.setProperty('--bzs-navigation-drawer-background',
                    'linear-gradient(90deg, rgb(250 20 50) 50%, rgb(15 200 75) 50%)');
                drawer.querySelector('[data-bzs-glass-layer="navigation"]').replaceChildren();
                content.prepend(drawer);
            }
            """);
        var drawer = Page.Locator("#optical-lifecycle-drawer [data-bzs-glass-layer='navigation']");
        await Expect(drawer).ToBeVisibleAsync();
        await AssertCustomBackgroundAsync(drawer);

        await SetImageSourceAsync();
        await Expect(button.Locator("canvas")).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await AssertCustomBackgroundAsync(drawer);

        await Page.EvaluateAsync(
            """
            () => {
                window.drawerSceneLoss = opticalProbe.contexts.at(-1).getExtension('WEBGL_lose_context');
                if (!drawerSceneLoss) throw new Error('Renderer context loss is unavailable');
                drawerSceneLoss.loseContext();
            }
            """);
        await Expect(button.Locator("canvas")).ToHaveCountAsync(0, new() { Timeout = 5_000 });
        await AssertCustomBackgroundAsync(drawer);

        await Page.EvaluateAsync("() => drawerSceneLoss.restoreContext()");
        await Expect(button.Locator("canvas")).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await AssertCustomBackgroundAsync(drawer);
        await Page.Locator("#optical-lifecycle-drawer").EvaluateAsync(
            "drawer => drawer.style.removeProperty('--bzs-navigation-drawer-background')");
        await Expect(drawer.Locator("canvas")).ToBeVisibleAsync(new() { Timeout = 5_000 });
        AssertNoUnexpectedBrowserErrors();
    }

    private static async Task AssertCustomBackgroundAsync(ILocator drawer)
    {
        var image = PngScreenshot.Load(await drawer.ScreenshotAsync());
        var left = image[image.Width / 4, image.Height / 2];
        var right = image[image.Width * 3 / 4, image.Height / 2];
        Assert.True(left.R > 225 && left.G < 45 && left.B < 75, $"Expected red in the left half, got {left}.");
        Assert.True(right.R < 40 && right.G > 175 && right.B < 100, $"Expected green in the right half, got {right}.");
    }

    private async Task<ILocator> OpenStandaloneButtonAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.ThemeFoundation, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Open dialog", Exact = true })).ToBeEnabledAsync();
        await Page.GetByTestId("optical-scene").EvaluateAsync(
            """
            original => {
                const scene = original.cloneNode(false);
                scene.dataset.testid = 'optical-lifecycle-scene';
                scene.dataset.bzsQuality = 'optical';
                scene.dataset.bzsTheme = 'light';
                scene.style.cssText = 'position: fixed; left: 64px; top: 64px; width: 480px; height: 160px; z-index: 9999';
                const background = original.firstElementChild.cloneNode(false);
                const content = original.lastElementChild.cloneNode(false);
                content.style.padding = '56px 96px';
                const button = original.querySelector('button[data-bzs-variant="secondary"]').cloneNode(true);
                button.dataset.bzsColor = 'neutral';
                content.append(button);
                scene.append(background, content);
                document.body.append(scene);
            }
            """);
        await Page.RouteAsync("**/optical-lifecycle-stripes.svg", route => route.FulfillAsync(new()
        {
            ContentType = "image/svg+xml",
            Body = """
                <svg xmlns="http://www.w3.org/2000/svg" width="480" height="160">
                  <rect width="480" height="160" fill="#101020"/>
                  <rect x="86" width="28" height="160" fill="#f8f8ff"/>
                  <rect x="150" width="30" height="160" fill="#32c6ff"/>
                </svg>
                """,
        }));
        return Page.GetByTestId("optical-lifecycle-scene").GetByRole(AriaRole.Button);
    }

    private Task SetImageSourceAsync() => Page.GetByTestId("optical-lifecycle-scene").EvaluateAsync(
        """
        async scene => {
            const optics = await import('./_content/Bzs.Blazor/Components/Optics/BzsOpticalBackground.razor.js');
            optics.setSource(scene, scene.firstElementChild, 1, 'image', 'optical-lifecycle-stripes.svg');
        }
        """);

    private Task WaitForPaintAsync() => Page.EvaluateAsync(
        "() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");

    private static Task<int[]> ReadCenterLineAsync(ILocator layer) => layer.EvaluateAsync<int[]>(
        """
        canvas => Array.from(canvas.getContext('2d').getImageData(0, canvas.height >> 1, canvas.width, 1).data)
        """);
}
