using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ShaderEffectsPackageSmokeTests
{
    [CombinedPackageFact]
    public async Task BackgroundPresetsRepaintTheSameSurfaceAndRespectMotionAndContextLoss()
    {
        BeginBrowserGateTest();
        await OpenAsync("shader-background-smoke");
        await Button("Add shader").ClickAsync();
        await Expect(Canvas).ToBeVisibleAsync();
        var background = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background" });
        var draft = Page.GetByRole(AriaRole.Textbox, new() { Name = "Background draft" });
        var image = await ReadImageAsync();
        var images = new HashSet<string> { image };
        await draft.FillAsync("Keep editing while the background changes");

        foreach (var preset in new[] { "Aurora", "Beams", "Waves", "Grid", "Noise", "Gradient", "Waves" })
        {
            await background.SelectOptionAsync(preset);
            await WaitForNewImageAsync(image);
            image = await ReadImageAsync();
            images.Add(image);
        }

        Assert.Equal(6, images.Count);
        await Page.Locator("input[type=color]").FillAsync("#472379");
        await WaitForNewImageAsync(image);
        image = await ReadImageAsync();
        await Page.GetByRole(AriaRole.Slider, new() { Name = "Intensity" }).FocusAsync();
        await Page.Keyboard.PressAsync("Home");
        await WaitForNewImageAsync(image);

        var width = await Canvas.EvaluateAsync<int>("canvas => canvas.width");
        await Page.SetViewportSizeAsync(780, 860);
        await Page.WaitForFunctionAsync("width => document.querySelector('#shader-smoke-canvas').width < width", width);
        await Expect(draft).ToHaveValueAsync("Keep editing while the background changes");

        await Page.GetByRole(AriaRole.Slider, new() { Name = "Intensity" }).PressAsync("End");
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Animate background" }).CheckAsync();
        await WaitForNewImageAsync(await ReadImageAsync());
        await Canvas.EvaluateAsync("""
            canvas => {
                window.renderedBackgroundFrames = 0;
                canvas.addEventListener('bzs-optical-frame', () => window.renderedBackgroundFrames++);
            }
            """);
        await Page.WaitForFunctionAsync("() => window.renderedBackgroundFrames > 0");

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(Page.GetByText("Static background alternative")).ToBeVisibleAsync();
        await Expect(Canvas).ToBeHiddenAsync();
        var frames = await Page.EvaluateAsync<int>("window.renderedBackgroundFrames");
        await SceneFramesAsync(8);
        Assert.Equal(frames, await Page.EvaluateAsync<int>("window.renderedBackgroundFrames"));
        Assert.Equal(0, await Canvas.EvaluateAsync<int>("canvas => canvas.width"));

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await Expect(Canvas).ToBeVisibleAsync();
        await using var graphics = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2').getExtension('WEBGL_lose_context')");
        await graphics.EvaluateAsync("extension => extension.loseContext()");
        await Expect(Page.GetByText("Static background alternative")).ToBeVisibleAsync();
        await draft.FillAsync("Edited through graphics loss");
        await graphics.EvaluateAsync("extension => extension.restoreContext()");
        await Expect(Canvas).ToBeVisibleAsync();
        await Expect(draft).ToHaveValueAsync("Edited through graphics loss");

        await using var gl = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
        await Button("Remove shader").ClickAsync();
        await Expect(Canvas).ToHaveCountAsync(0);
        Assert.True(await gl.EvaluateAsync<bool>("context => context.isContextLost()"));
        AssertNoUnexpectedBrowserErrors();
    }

    private Task<string> ReadImageAsync() => Canvas.EvaluateAsync<string>("canvas => canvas.toDataURL()");

    private Task WaitForNewImageAsync(string before) => Page.WaitForFunctionAsync("""
        before => {
            const canvas = document.getElementById('shader-smoke-canvas');
            return canvas?.width > 0 && canvas.toDataURL() !== before;
        }
        """, before, new() { Timeout = 5000 });

    private Task SceneFramesAsync(int count) => Page.EvaluateAsync("""
        count => new Promise(resolve => {
            const next = () => --count === 0 ? resolve() : requestAnimationFrame(next);
            requestAnimationFrame(next);
        })
        """, count);
}
