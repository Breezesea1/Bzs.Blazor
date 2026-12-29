using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ShaderEffectsPackageSmokeTests
{
    [CombinedPackageFact]
    public async Task FluidRespondsLocallyToMouseAndTouchAndSurvivesQualityAndSizeChanges()
    {
        BeginBrowserGateTest();
        var baseUri = await OpenAsync("shader-background-smoke");
        var mode = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background", Exact = true });
        await mode.SelectOptionAsync("Fluid");
        await Button("Add shader").ClickAsync();
        await Expect(Canvas).ToBeVisibleAsync();
        var image = await ReadImageAsync();
        var bounds = (await Canvas.BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(bounds.X + bounds.Width * .28f, bounds.Y + bounds.Height * .65f);
        await WaitForNewImageAsync(image);

        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Animate background" }).CheckAsync();
        await Page.Mouse.MoveAsync(bounds.X + bounds.Width * .48f, bounds.Y + bounds.Height * .58f, new() { Steps = 6 });
        await WaitForNewImageAsync(await ReadImageAsync());
        var width = await Canvas.EvaluateAsync<int>("canvas => canvas.width");
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Render quality" }).SelectOptionAsync("High");
        await Page.WaitForFunctionAsync("width => document.querySelector('#shader-smoke-canvas').width > width", width);
        await Page.SetViewportSizeAsync(760, 880);
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Animate background" }).UncheckAsync();
        await SceneFramesAsync(4);
        image = await ReadImageAsync();
        var draft = Page.GetByRole(AriaRole.Textbox, new() { Name = "Background draft" });
        await draft.ClickAsync();
        await draft.FillAsync("Fluid leaves foreground input available");
        await SceneFramesAsync(5);
        Assert.Equal(image, await ReadImageAsync());

        await using var old = await Canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
        await Button("Remove shader").ClickAsync();
        await Expect(Canvas).ToHaveCountAsync(0);
        Assert.True(await old.EvaluateAsync<bool>("gl => gl.isContextLost()"));
        await Button("Add shader").ClickAsync();
        await Expect(Canvas).ToBeVisibleAsync();

        var touch = await NewObservedPageAsync(new() { HasTouch = true, ViewportSize = new() { Width = 740, Height = 900 } });
        await touch.GotoAsync(new Uri(baseUri, "shader-background-smoke").AbsoluteUri);
        await Expect(touch.GetByRole(AriaRole.Button, new() { Name = "Add shader" })).ToBeEnabledAsync();
        await touch.GetByRole(AriaRole.Combobox, new() { Name = "Background", Exact = true }).SelectOptionAsync("Fluid");
        await touch.GetByRole(AriaRole.Button, new() { Name = "Add shader" }).ClickAsync();
        var touchCanvas = touch.Locator("#shader-smoke-canvas");
        await Expect(touchCanvas).ToBeVisibleAsync();
        var beforeTouch = await touchCanvas.EvaluateAsync<string>("canvas => canvas.toDataURL()");
        var touchBounds = (await touchCanvas.BoundingBoxAsync())!;
        await touch.Touchscreen.TapAsync(touchBounds.X + touchBounds.Width * .75f, touchBounds.Y + touchBounds.Height * .7f);
        await touch.WaitForFunctionAsync("before => document.querySelector('#shader-smoke-canvas').toDataURL() !== before", beforeTouch);
        await touch.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(touch.GetByText("Static background alternative")).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors();
    }
}
