using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class AppearanceTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task DensityChangesFiveIndependentSizesAndPreservesTouchTargets()
    {
        BeginBrowserGateTest();
        await OpenAsync(Page);
        var sizes = Page.GetByTestId("control-sizes").GetByRole(AriaRole.Button);
        Assert.Equal(5, await sizes.CountAsync());
        Assert.Equal(new[] { 24, 30, 36, 42, 48 }, await HeightsAsync(sizes));
        await Page.GetByTestId("foundation-theme")
            .GetByRole(AriaRole.Button, new() { Name = "Comfortable density", Exact = true }).ClickAsync();
        await Expect(Page.GetByTestId("foundation-theme")).ToHaveAttributeAsync("data-bzs-density", "comfortable");
        Assert.Equal(new[] { 32, 38, 44, 50, 56 }, await HeightsAsync(sizes));

        var touch = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            IsMobile = true,
            ViewportSize = new() { Width = 400, Height = 880 },
        });
        await OpenAsync(touch);
        var targets = touch.GetByTestId("control-sizes").GetByRole(AriaRole.Button);
        Assert.Equal(new[] { 32, 38, 44, 50, 56 }, await HeightsAsync(targets));
        await touch.GetByTestId("foundation-theme")
            .GetByRole(AriaRole.Button, new() { Name = "Compact density", Exact = true }).TapAsync();
        await Expect(touch.GetByTestId("foundation-theme")).ToHaveAttributeAsync("data-bzs-density", "compact");
        Assert.Equal(new[] { 24, 30, 36, 42, 48 }, await HeightsAsync(targets));
        await touch.EvaluateAsync("document.documentElement.style.fontSize = '200%'");
        Assert.True(await targets.EvaluateAllAsync<bool>(
            """
            nodes => nodes.every((el, i) => {
              const r = el.getBoundingClientRect();
              return el.scrollWidth <= el.clientWidth + 1 && nodes.slice(i+1).every(other => {
                const b = other.getBoundingClientRect();
                return b.left >= r.right || b.right <= r.left || b.top >= r.bottom || b.bottom <= r.top;
              });
            })
            """));
    }

    [Fact]
    public async Task OnePanelSoftensTheBackdropAndSolidKeepsControlsUsable()
    {
        BeginBrowserGateTest();
        await OpenAsync(Page);
        var layer = Page.GetByTestId("material-layer");
        var cancel = layer.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true });
        var save = layer.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true });
        var material = Page.GetByRole(AriaRole.Combobox, new() { Name = "Material", Exact = true });
        await material.SelectOptionAsync("basic");
        await Expect(layer).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Expect(save).ToHaveCSSAsync("backdrop-filter", "none");
        Assert.Equal(80, await ControlContrast.BackgroundOpacityPercentAsync(layer));
        Assert.Equal(80, await ControlContrast.BackgroundOpacityPercentAsync(cancel));
        await material.SelectOptionAsync("solid");
        await Expect(layer).ToHaveCSSAsync("backdrop-filter", "none");
        Assert.Equal(100, await ControlContrast.BackgroundOpacityPercentAsync(layer));
        Assert.Equal(100, await ControlContrast.BackgroundOpacityPercentAsync(cancel));
        await save.FocusAsync();
        await save.PressAsync("Enter");
        await Expect(layer).ToContainTextAsync("Actions · 1");
        await Expect(save).ToBeFocusedAsync();
        await Expect(Page.GetByTestId("foundation-theme")).ToHaveAttributeAsync("data-bzs-theme", "light");
    }

    [Fact]
    public async Task NeighboursReflectLightInTheGapWithoutHoverActivationOrIdleUpdates()
    {
        BeginBrowserGateTest();
        await OpenAsync(Page);
        var layer = Page.GetByTestId("material-layer");
        var actions = layer.GetByRole(AriaRole.Button);
        var cancel = actions.Nth(0);
        var save = actions.Nth(1);
        var disabled = actions.Nth(2);
        await layer.ScrollIntoViewIfNeededAsync();
        await Page.Mouse.MoveAsync(0, 0);
        var left = (await cancel.BoundingBoxAsync())!;
        var right = (await save.BoundingBoxAsync())!;
        var unlit = await cancel.ScreenshotAsync();
        var next = await save.ScreenshotAsync();
        var inert = await disabled.ScreenshotAsync();
        await Page.Mouse.MoveAsync((left.X + left.Width + right.X) / 2, left.Y + left.Height / 2);
        await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
        Assert.False(await actions.EvaluateAllAsync<bool>("items => items.some(item => item.matches(':hover'))"));
        Assert.False(Enumerable.SequenceEqual(unlit, await cancel.ScreenshotAsync()));
        Assert.False(Enumerable.SequenceEqual(next, await save.ScreenshotAsync()));
        await Expect(layer).ToContainTextAsync("Actions · 0");
        await disabled.HoverAsync();
        Assert.True(Enumerable.SequenceEqual(inert, await disabled.ScreenshotAsync()));
        await save.HoverAsync();
        await Page.Mouse.DownAsync();
        await Expect(save).ToHaveCSSAsync("transform", "matrix(0.98, 0, 0, 0.98, 0, 0)");
        await Page.Mouse.MoveAsync(0, 0);
        await Page.Mouse.UpAsync();
        await Expect(save).ToHaveCSSAsync("transform", "none");
        await Expect(layer).ToContainTextAsync("Actions · 0");
        await save.HoverAsync();
        var writes = await save.EvaluateAsync<int>(
            """
            async el => {
                await new Promise(resolve => setTimeout(resolve, 300));
                let updates = 0;
                const observer = new MutationObserver(records => updates += records.length);
                observer.observe(el, {attributes:true});
                await new Promise(resolve => setTimeout(resolve, 350));
                observer.disconnect();
                return updates;
            }
            """);
        Assert.Equal(0, writes);
    }

    [Fact]
    public async Task MotionCanBeDisabledWithoutChangingMaterialOrFocus()
    {
        BeginBrowserGateTest();
        await OpenAsync(Page);
        var layer = Page.GetByTestId("material-layer");
        var save = layer.GetByRole(AriaRole.Button, new() { Name = "Save", Exact = true });
        var motion = Page.GetByRole(AriaRole.Combobox, new() { Name = "Motion", Exact = true });
        await motion.SelectOptionAsync("Spring");
        await Expect(save).ToHaveCSSAsync("transition-duration", new System.Text.RegularExpressions.Regex("0[.]26s"));
        await motion.SelectOptionAsync("Off");
        await Expect(save).ToHaveCSSAsync("transition-duration", "0s");
        await Expect(layer).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await save.FocusAsync();
        await save.PressAsync("Space");
        await Expect(layer).ToContainTextAsync("Actions · 1");
        await Expect(save).ToBeFocusedAsync();
        await motion.SelectOptionAsync("Smooth");
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(save).ToHaveCSSAsync("transition-duration", "0s");
    }

    [Fact]
    public async Task DestructiveFormActionsKeepTheirMeaningAndLayoutDuringSubmission()
    {
        BeginBrowserGateTest();
        await OpenAsync(Page);
        var form = Page.GetByTestId("native-actions");
        var submit = form.GetByRole(AriaRole.Button, new() { Name = "Remove item" });
        var finish = form.GetByRole(AriaRole.Button, new() { Name = "Finish action" });
        var reset = form.GetByRole(AriaRole.Button, new() { Name = "Reset action" });
        await Expect(submit).ToHaveAttributeAsync("data-intent", "remove");
        await Expect(submit).ToHaveAttributeAsync("type", "submit");
        await Expect(reset).ToHaveAttributeAsync("type", "reset");
        await submit.ScrollIntoViewIfNeededAsync();
        var origin = (await finish.BoundingBoxAsync())!;
        var destructive = await submit.EvaluateAsync<string>("b => getComputedStyle(b).getPropertyValue('--bzs-error').trim()");
        Assert.Equal("#AE2438", destructive);
        await Expect(submit).ToHaveCSSAsync("background-color", "rgb(174, 36, 56)");
        await Expect(finish).ToHaveCSSAsync("color", "rgb(27, 36, 42)");
        await submit.FocusAsync();
        await submit.PressAsync("Enter");
        await Expect(submit).ToBeDisabledAsync();
        await Expect(submit).ToHaveAttributeAsync("aria-busy", "true");
        await submit.EvaluateAsync("b => b.click()");
        await Expect(form).ToContainTextAsync("Submitted · 1");
        var after = (await finish.BoundingBoxAsync())!;
        Assert.Equal((origin.X, origin.Y), (after.X, after.Y));
        await finish.ClickAsync();
        await Expect(submit).ToBeEnabledAsync();
        await reset.ClickAsync();
        await Expect(form).ToContainTextAsync("Submitted · 0");
    }

    private async Task OpenAsync(IPage page)
    {
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.English));
        await Expect(page.GetByTestId("foundation-theme").GetByRole(AriaRole.Status))
            .ToContainTextAsync("Interactive runtime ready");
    }

    private static Task<int[]> HeightsAsync(ILocator controls) =>
        controls.EvaluateAllAsync<int[]>("items => items.map(item => item.offsetHeight)");
}
