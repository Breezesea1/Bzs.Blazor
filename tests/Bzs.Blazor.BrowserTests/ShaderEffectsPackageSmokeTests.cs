using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ShaderEffectsPackageSmokeTests : BrowserGatePageTest
{
    private const string EffectsAssetPath = "/_content/Bzs.Blazor.Effects/";
    private const string GraphicsAssetPath = EffectsAssetPath + "Components/Graphics/";
    private ILocator Canvas => Page.Locator("#shader-smoke-canvas");

    [CombinedPackageFact]
    public async Task AuthorShaderRespondsToParametersAndRecoversFromACompileError()
    {
        BeginBrowserGateTest();
        var requests = new ConcurrentQueue<Uri>();
        Page.Request += (_, request) => requests.Enqueue(new Uri(request.Url));
        var baseUri = await OpenAsync();
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.Contains(EffectsAssetPath, StringComparison.Ordinal));

        await Button("Add shader").ClickAsync();
        await WaitForPixelAsync(255, 0, 0);
        Assert.Contains(requests, uri => uri.AbsolutePath.Contains(GraphicsAssetPath, StringComparison.Ordinal));
        Assert.All(requests, uri => Assert.Equal(baseUri.Authority, uri.Authority));

        await Canvas.EvaluateAsync("""
            canvas => canvas.addEventListener('bzs-optical-frame', () => {
                const gl = canvas.getContext('webgl2');
                const pixel = new Uint8Array(4);
                gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
                window.opticalFramePixel = [...pixel];
                requestAnimationFrame(() => {
                    const copy = document.createElement('canvas');
                    copy.width = copy.height = 1;
                    const context = copy.getContext('2d');
                    context.drawImage(canvas, 0, 0, 1, 1);
                    window.opticalCopyPixel = [...context.getImageData(0, 0, 1, 1).data];
                });
            }, { once: true })
            """);
        await Button("Change color").ClickAsync();
        await WaitForPixelAsync(0, 0, 255);
        Assert.Equal(new[] { 0, 0, 255, 255 }, await Page.EvaluateAsync<int[]>("window.opticalFramePixel"));
        await Page.WaitForFunctionAsync("() => Boolean(window.opticalCopyPixel)");
        Assert.Equal(new[] { 0, 0, 255, 255 }, await Page.EvaluateAsync<int[]>("window.opticalCopyPixel"));
        var draft = Page.GetByRole(AriaRole.Textbox, new() { Name = "Scene draft" });
        await draft.FillAsync("Draft survives a shader edit");

        await Button("Break shader").ClickAsync();
        await Expect(Page.GetByText("Static shader alternative")).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync(new Regex("Check the fragment shader|请检查片段着色器"));
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync("missingValue");
        await Expect(draft).ToHaveValueAsync("Draft survives a shader edit");

        await Button("Fix shader").ClickAsync();
        await WaitForPixelAsync(0, 0, 255);
        await Expect(Page.GetByText("Static shader alternative")).ToBeHiddenAsync();
        await Expect(draft).ToHaveValueAsync("Draft survives a shader edit");
        AssertNoUnexpectedBrowserErrors();
    }

    [CombinedPackageFact]
    public async Task StaticGraphicsKeepForegroundAndFallbackWithoutLoadingEffectsAssets()
    {
        BeginBrowserGateTest();
        var requests = new ConcurrentQueue<Uri>();
        Page.Request += (_, request) => requests.Enqueue(new Uri(request.Url));
        var baseUri = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        await Page.GotoAsync(new Uri(baseUri, "shader-static-smoke").AbsoluteUri);

        await Expect(Page.GetByText("Static aurora illustration")).ToBeVisibleAsync();
        await Expect(Page.GetByText("Static texture illustration")).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Aurora title" }).FillAsync("Northern lights");
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Texture title" }).FillAsync("Signal box");
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.Contains(EffectsAssetPath, StringComparison.Ordinal));
        AssertNoUnexpectedBrowserErrors();
    }

    [CombinedPackageFact]
    public async Task AShaderMountRecoversWhenWebGlBecomesAvailable()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync("""
            window.shaderWebGlAvailable = false;
            const originalContext = HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext = function(type, ...options) {
                if (type === 'webgl2' && !window.shaderWebGlAvailable) return null;
                return originalContext.call(this, type, ...options);
            };
            """);
        await OpenAsync();
        await Button("Add shader").ClickAsync();
        await Expect(Page.GetByText("Static shader alternative")).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync(new Regex("WebGL 2 is unavailable|WebGL 2 不可用"));

        await Page.EvaluateAsync("window.shaderWebGlAvailable = true");
        await Button("Change color").ClickAsync();
        await WaitForPixelAsync(0, 0, 255);

        await using var context = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Plain package page" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Static SSR package smoke" })).ToBeVisibleAsync();
        Assert.True(await context.EvaluateAsync<bool>("gl => gl.isContextLost()"));

        await Page.GoBackAsync();
        await Button("Add shader").ClickAsync();
        await WaitForPixelAsync(255, 0, 0);
        AssertNoUnexpectedBrowserErrors();
    }

    [CombinedPackageFact]
    public async Task TextureSceneStaysInFallbackUntilItsRestored2DSourcePublishesAFrame()
    {
        BeginBrowserGateTest();
        await OpenAsync("shader-texture-smoke");
        await Button("Add shader").ClickAsync();
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Animate texture" }).UncheckAsync();
        await Button("Replace texture").ClickAsync();

        var source = Page.Locator("#texture-source-first");
        await Expect(source).ToBeVisibleAsync();
        await source.EvaluateAsync("""
            current => {
                const replacement = document.createElement('canvas');
                replacement.id = current.id;
                replacement.width = replacement.height = 64;
                replacement.hidden = true;
                current.removeAttribute('id');
                current.after(replacement);
                const context = replacement.getContext('2d');
                context.fillStyle = '#ff0000';
                context.fillRect(0, 0, replacement.width, replacement.height);
                replacement.dispatchEvent(new Event('bzs-optical-frame'));
            }
            """);
        await WaitForTextureColorAsync(0, 2);

        var fallback = Page.GetByText("Static texture alternative");
        await Expect(fallback).ToBeHiddenAsync();
        await source.DispatchEventAsync("contextlost");
        await Button("Rotate view").ClickAsync();
        await Expect(fallback).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await Expect(Page.Locator("#texture-view canvas")).ToBeHiddenAsync();

        await source.EvaluateAsync("""
            canvas => {
                canvas.dispatchEvent(new Event('bzs-optical-frame'));
                canvas.dispatchEvent(new Event('contextrestored'));
                canvas.width = 0;
                canvas.dispatchEvent(new Event('bzs-optical-frame'));
                canvas.width = 128;
                const context = canvas.getContext('2d');
                context.fillStyle = '#0000ff';
                context.fillRect(0, 0, canvas.width, canvas.height);
            }
            """);
        await Button("Rotate view").ClickAsync();
        await SceneFramesAsync(3);
        await Expect(fallback).ToBeVisibleAsync();
        await Expect(Page.Locator("#texture-view canvas")).ToBeHiddenAsync();

        await source.DispatchEventAsync("bzs-optical-frame");
        await WaitForTextureColorAsync(2, 0);
        await Expect(fallback).ToBeHiddenAsync();
        AssertNoUnexpectedBrowserErrors();
    }

    [CombinedPackageFact]
    public async Task RemovingTheSurfaceDuringItsModuleRequestLeavesNoLateRenderer()
    {
        BeginBrowserGateTest();
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.AddInitScriptAsync("""
            window.shaderContexts = 0;
            const originalContext = HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext = function(type, ...options) {
                if (type === 'webgl2' && this.id === 'shader-smoke-canvas') window.shaderContexts++;
                return originalContext.call(this, type, ...options);
            };
            """);
        await Page.RouteAsync("**/Components/Graphics/BzsShaderSurface*.js", async route =>
        {
            requested.TrySetResult();
            await resume.Task;
            await route.ContinueAsync();
        });
        await OpenAsync();
        await Button("Add shader").ClickAsync();
        try
        {
            await requested.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Button("Remove shader").ClickAsync();
            await Expect(Canvas).ToHaveCountAsync(0);
        }
        finally
        {
            resume.TrySetResult();
        }

        await Page.WaitForFunctionAsync("""
            () => performance.getEntriesByType('resource').some(entry => entry.name.includes('/Graphics/BzsShaderSurface'))
            """);
        await Page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.shaderContexts"));
        await Button("Add shader").ClickAsync();
        await WaitForPixelAsync(255, 0, 0);
        AssertNoUnexpectedBrowserErrors();
    }

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private async Task<Uri> OpenAsync(string page = "shader-smoke")
    {
        var baseUri = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        await Page.GotoAsync(new Uri(baseUri, page).AbsoluteUri);
        await Expect(Button("Add shader")).ToBeEnabledAsync();
        return baseUri;
    }

    private async Task WaitForPixelAsync(int red, int green, int blue)
    {
        await Expect(Canvas).ToBeVisibleAsync();
        await Page.WaitForFunctionAsync("""
            ({ red, green, blue }) => {
                const canvas = document.getElementById('shader-smoke-canvas');
                const gl = canvas?.getContext('webgl2');
                if (!gl || gl.isContextLost()) return false;
                const pixel = new Uint8Array(4);
                gl.readPixels(0, 0, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
                return pixel[0] === red && pixel[1] === green && pixel[2] === blue && pixel[3] === 255;
            }
            """, new { red, green, blue });
    }

    private Task WaitForTextureColorAsync(int dominant, int opposite) => Page.WaitForFunctionAsync("""
        ({ dominant, opposite }) => {
            const canvas = document.querySelector('#texture-view canvas');
            if (!canvas?.width || !canvas.height) return false;
            const gl = canvas.getContext('webgl2');
            if (!gl || gl.isContextLost()) return false;
            const pixel = new Uint8Array(4);
            gl.readPixels(canvas.width >> 1, canvas.height >> 1, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
            return pixel[dominant] > 80 && pixel[opposite] < 20;
        }
        """, new { dominant, opposite }, new() { Timeout = 5_000 });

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
