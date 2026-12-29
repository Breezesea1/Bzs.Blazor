using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceEffectsTests
{
    [Fact]
    public async Task CardKeepsItsActionWhenAttractionIsOff()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "effect-card", "Effect card");
        var save = preview.GetByRole(AriaRole.Button, new() { Name = "Save board" });
        await Expect(preview.GetByText("Pointer attraction", new() { Exact = true })).ToBeVisibleAsync();
        await save.PressAsync("Enter");
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Board saved");
        var article = preview.GetByRole(AriaRole.Article);
        await Page.Mouse.MoveAsync(1, 1);
        var active = PngScreenshot.Load(await article.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        await SetAlternateAsync("Turn off pointer attraction");
        await Expect(preview.GetByText("Steady card", new() { Exact = true })).ToBeVisibleAsync();
        var steady = PngScreenshot.Load(await article.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        AssertCardHasNoContinuousStroke(active, steady);
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Board saved");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Remove saved board" }).PressAsync("Space");
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Board unsaved");
        AssertNoUnexpectedBrowserErrors("effect card reference");
    }

    private static void AssertCardHasNoContinuousStroke(PngScreenshot active, PngScreenshot steady)
    {
        Assert.Equal((steady.Width, steady.Height), (active.Width, active.Height));
        // Compare the straight segments, away from the curved highlights.
        // A local reflection may touch a side without framing the whole card.
        bool Different(int x, int y)
        {
            var a = active[x, y];
            var b = steady[x, y];
            return Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B))) >= 48;
        }

        bool Covered(int length, Func<int, bool> bright) =>
            Enumerable.Range(length / 4, length / 2).Count(bright) >= length * .4;
        var w = active.Width;
        var h = active.Height;
        var outlined = Covered(w, x => Different(x, 1)) && Covered(w, x => Different(x, h - 2)) &&
            Covered(h, y => Different(1, y)) && Covered(h, y => Different(w - 2, y));
        Assert.False(outlined, "Attraction should not frame all four edges of a resting card.");
    }

    [Fact]
    public async Task DockActionsWorkAtBothSizes()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "effect-dock", "Effect dock");
        var board = preview.GetByRole(AriaRole.Button, new() { Name = "Open board" });
        var notes = preview.GetByRole(AriaRole.Button, new() { Name = "Open notes" });
        await board.PressAsync("Enter");
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Board opened");
        var medium = await notes.BoundingBoxAsync();
        await SetAlternateAsync("Use large dock actions");
        var large = await notes.BoundingBoxAsync();
        Assert.NotNull(medium);
        Assert.NotNull(large);
        Assert.True(large.Height > medium.Height);
        await notes.PressAsync("Space");
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Notes opened");
        AssertNoUnexpectedBrowserErrors("effect dock reference");
    }

    [Fact]
    public async Task MenuKeepsItsDestinationWhenMotionIsOff()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "fluid-menu", "Fluid menu");
        await preview.GetByRole(AriaRole.Button, new() { Name = "Workspace views · Overview" }).PressAsync("Enter");
        var menu = preview.GetByRole(AriaRole.Menu, new() { Name = "Workspace views" });
        await Expect(menu.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Overview" })).ToHaveAttributeAsync("aria-checked", "true");
        await menu.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Activity" }).PressAsync("Enter");
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Current view · Activity");
        await SetAlternateAsync("Open without animation");
        var trigger = preview.GetByRole(AriaRole.Button, new() { Name = "Workspace views · Activity" });
        await trigger.PressAsync("Enter");
        await Expect(menu.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Activity" })).ToHaveAttributeAsync("aria-checked", "true");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(menu).ToBeHiddenAsync();
        await Expect(trigger).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("fluid menu reference");
    }

    [Fact]
    public async Task PillNavigationCommunicatesAcceptedAndUnavailableDestinations()
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(server.Urls, "pill-navigation", "Pill navigation");
        var navigation = preview.GetByRole(AriaRole.Navigation, new() { Name = "Project sections" });
        var activity = navigation.GetByRole(AriaRole.Button, new() { Name = "Activity" });
        var overview = navigation.GetByRole(AriaRole.Button, new() { Name = "Overview" });
        // The active destination has a filled pill. The inactive one
        // must not compete with it by drawing an equally strong perimeter.
        await CheckPillsAsync(overview, activity);
        await activity.PressAsync("Enter");
        await Expect(activity).ToHaveAttributeAsync("aria-current", "page");
        await Expect(activity).ToBeFocusedAsync();
        await Expect(overview).Not.ToHaveAttributeAsync("aria-current", "page");
        await CheckPillsAsync(activity, overview);
        await Expect(preview.GetByRole(AriaRole.Status)).ToHaveTextAsync("Current section · Activity");
        await overview.PressAsync("Space");
        await SetAlternateAsync("Disable activity");
        await Expect(activity).ToBeDisabledAsync();
        await Expect(overview).ToHaveAttributeAsync("aria-current", "page");
        await Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        await overview.PressAsync("Space");
        await Expect(overview).ToBeFocusedAsync();
        await Expect(overview).ToHaveAttributeAsync("aria-current", "page");
        await Expect(activity).ToBeDisabledAsync();
        await Expect(overview).ToHaveCSSAsync("outline-style", "solid");
        AssertNoUnexpectedBrowserErrors("pill navigation reference");
    }

    private async Task CheckPillsAsync(ILocator current, ILocator other)
    {
        await Page.WaitForFunctionAsync("""
            ([current, other]) => getComputedStyle(current).backgroundColor !== getComputedStyle(other).backgroundColor
            """, new object?[] { await current.ElementHandleAsync(), await other.ElementHandleAsync() });
        foreach (var pill in new[] { current, other })
        {
            Assert.True((await pill.BoundingBoxAsync())!.Height >= 40, "Keep the 2.5rem navigation target.");
            var frame = await pill.EvaluateAsync<bool>("""
                el => {
                    const s = getComputedStyle(el);
                    const ctx = document.createElement('canvas').getContext('2d');
                    return ['Top', 'Right', 'Bottom', 'Left'].every(side => {
                        if (!parseFloat(s['border' + side + 'Width'])) return false;
                        ctx.clearRect(0, 0, 1, 1);
                        ctx.fillStyle = s['border' + side + 'Color'];
                        ctx.fillRect(0, 0, 1, 1);
                        return ctx.getImageData(0, 0, 1, 1).data[3] >= 128;
                    });
                }
                """);
            Assert.False(frame, "Pill navigation should identify the current section without outlining every action.");
        }
    }
}
