using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class EffectsNavigationBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task PillsAndFluidMenuSkipDisabledDestinationsAndRestoreFocus()
    {
        BeginBrowserGateTest();
        var lab = await OpenAsync(Page);
        var pills = lab.GetByRole(AriaRole.Navigation, new() { Name = "Signal stations" });
        var studio = Button(pills, "Studio");
        var library = Button(pills, "Library");
        await Expect(studio).ToHaveAttributeAsync("aria-current", "page");
        await Expect(Button(pills, "Archive")).ToBeDisabledAsync();

        await studio.FocusAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(library).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(library).ToHaveAttributeAsync("aria-current", "page");
        await Expect(lab.GetByRole(AriaRole.Heading, new() { Name = "Library", Exact = true })).ToBeVisibleAsync();

        var trigger = Button(lab, "Switch station · Library");
        await trigger.PressAsync("ArrowDown");
        var menu = lab.GetByRole(AriaRole.Menu, new() { Name = "Switch station" });
        var studioItem = menu.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Studio" });
        var libraryItem = menu.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Library" });
        await Expect(studioItem).ToBeFocusedAsync();
        await Expect(libraryItem).ToHaveAttributeAsync("aria-checked", "true");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(libraryItem).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(menu).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
        await trigger.PressAsync("ArrowDown");
        await Expect(studioItem).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(studio).ToHaveAttributeAsync("aria-current", "page");
        await Expect(Button(lab, "Switch station · Studio")).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("pill and fluid menu keyboard interaction");
    }

    [Fact]
    public async Task SelectedDockCommandAttractsThePointerWithoutMovingItsHitTarget()
    {
        BeginBrowserGateTest();
        var lab = await OpenAsync(Page);
        var dock = lab.GetByRole(AriaRole.Group, new() { Name = "Signal commands" });
        var send = Button(dock, "Send signal");
        var review = Button(dock, "Check receiver");
        await send.ScrollIntoViewIfNeededAsync();
        var before = await send.BoundingBoxAsync();
        await send.HoverAsync(new() { Position = new() { X = 5, Y = 5 } });
        await Page.WaitForFunctionAsync("button => getComputedStyle(button, '::after').transform !== 'none'",
            await send.ElementHandleAsync());
        var after = await send.BoundingBoxAsync();
        Assert.NotNull(before);
        Assert.NotNull(after);
        Assert.Equal((before.X, before.Y, before.Width, before.Height), (after.X, after.Y, after.Width, after.Height));
        await send.ClickAsync(new() { Position = new() { X = 5, Y = 5 } });
        await Expect(lab.GetByText("Signal sent.", new() { Exact = true })).ToBeVisibleAsync();

        await review.HoverAsync(new() { Position = new() { X = 5, Y = 5 } });
        Assert.Equal("none", await review.EvaluateAsync<string>("button => getComputedStyle(button, '::after').transform"));
        await review.PressAsync("Space");
        await Expect(lab.GetByText("The receiver is offline.", new() { Exact = true })).ToBeVisibleAsync();

        await lab.GetByRole(AriaRole.Checkbox, new() { Name = "Card and dock attraction" }).UncheckAsync();
        await send.HoverAsync(new() { Position = new() { X = 5, Y = 5 } });
        Assert.Equal("none", await send.EvaluateAsync<string>("button => getComputedStyle(button, '::after').transform"));
        await send.ClickAsync();
        await Expect(lab.GetByText("Signal sent.", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("dock attraction and command identity");
    }

    [Fact]
    public async Task TouchAndLargeTextPreserveCommandsWhenMotionIsReducedAndOff()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ReducedMotion = ReducedMotion.Reduce,
            ViewportSize = new() { Width = 400, Height = 720 },
        });
        var lab = await OpenAsync(page);
        var initialSize = await Button(lab, "Switch station · Studio")
            .EvaluateAsync<double>("button => parseFloat(getComputedStyle(button).fontSize)");
        await page.EvaluateAsync("document.documentElement.style.fontSize = '200%'");
        var enlargedSize = await Button(lab, "Switch station · Studio")
            .EvaluateAsync<double>("button => parseFloat(getComputedStyle(button).fontSize)");
        Assert.Equal(initialSize * 2, enlargedSize);
        var pills = lab.GetByRole(AriaRole.Navigation, new() { Name = "Signal stations" });
        await Button(pills, "Library").TapAsync();
        await Expect(Button(pills, "Library")).ToHaveAttributeAsync("aria-current", "page");
        await Button(lab, "Switch station · Library").TapAsync();
        await lab.GetByRole(AriaRole.Menuitemcheckbox, new() { Name = "Studio" }).TapAsync();
        await Expect(Button(pills, "Studio")).ToHaveAttributeAsync("aria-current", "page");
        await lab.GetByRole(AriaRole.Combobox, new() { Name = "Preview motion" }).SelectOptionAsync("Off");
        await Button(lab, "Send signal").TapAsync();
        await Expect(lab.GetByText("Signal sent.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Button(lab, "Calibrate")).ToBeDisabledAsync();
        await Button(lab, "Check receiver").TapAsync();
        await Expect(lab.GetByText("The receiver is offline.", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("touch and motion settings");
    }

    [Fact]
    public async Task CardAttractionTracksMouseAndClearsUnderReducedMotion()
    {
        BeginBrowserGateTest();
        var lab = await OpenAsync(Page);
        var card = lab.GetByRole(AriaRole.Article);
        await card.ScrollIntoViewIfNeededAsync();
        var presentation = lab.Locator("[aria-hidden=true] > [data-kind=Attraction]");
        await card.HoverAsync(new() { Position = new() { X = 10, Y = 10 } });
        await Page.WaitForFunctionAsync("element => getComputedStyle(element).transform !== 'none'",
            await presentation.ElementHandleAsync());
        await Expect(card.GetByRole(AriaRole.Heading, new() { Name = "Studio" })).ToBeVisibleAsync();

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(presentation).ToHaveCSSAsync("transform", "none");
        await card.HoverAsync(new() { Position = new() { X = 20, Y = 20 } });
        await Expect(presentation).ToHaveCSSAsync("transform", "none");

        await lab.GetByRole(AriaRole.Checkbox, new() { Name = "Card and dock attraction" }).UncheckAsync();
        await Expect(presentation).ToHaveCountAsync(0);
        await Expect(card.GetByText("The signal console is ready.", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("card attraction and reduced motion");
    }

    private async Task<ILocator> OpenAsync(IPage page)
    {
        await page.GotoAsync(new Uri(new Uri(server.Urls.Root()), "labs/effects?culture=en-US").AbsoluteUri);
        var lab = page.GetByRole(AriaRole.Region, new() { Name = "Interactive effects", Exact = true });
        await Expect(lab.GetByRole(AriaRole.Combobox, new() { Name = "Preview motion" })).ToBeEnabledAsync();
        return lab;
    }

    private static ILocator Button(ILocator scope, string name) =>
        scope.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
}
