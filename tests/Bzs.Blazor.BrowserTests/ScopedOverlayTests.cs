using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ScopedOverlayTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TypeaheadTracksTheActiveOptionUntilExplicitCommit(bool reduce)
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = reduce ? ReducedMotion.Reduce : ReducedMotion.NoPreference });
        await Page.SetViewportSizeAsync(366, 496);
        var example = await OpenExampleAsync();
        var trigger = example.GetByRole(AriaRole.Combobox, new() { Name = "Page workspace" });
        await trigger.PressAsync("l");
        var option = example.GetByRole(AriaRole.Option, new() { Name = "Library", Exact = true });
        await Expect(option).ToBeVisibleAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-activedescendant", (await option.GetAttributeAsync("id"))!);
        await Expect(trigger).ToContainTextAsync("Studio");
        Assert.Equal(reduce ? "0s" : "0.16s",
            await option.EvaluateAsync<string>("el => getComputedStyle(el.closest('[popover]')).animationDuration"));
        await Page.Keyboard.PressAsync("Escape");
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToContainTextAsync("Studio");
        await trigger.PressAsync("w");
        await Expect(example.GetByRole(AriaRole.Option, new() { Name = "Workshop" })).ToBeInViewportAsync();
        await trigger.PressAsync("Enter");
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(trigger).ToContainTextAsync("Workshop");
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task OpenOptionListFollowsItsThemeScopeAndKeepsTheSearchActive()
    {
        BeginBrowserGateTest();
        var example = await OpenExampleAsync();
        var outerSelect = example.GetByRole(AriaRole.Combobox, new() { Name = "Page workspace" });
        var localSelect = example.GetByRole(AriaRole.Combobox, new() { Name = "Local workspace" });
        var list = example.GetByRole(AriaRole.Listbox, new() { Name = "Local workspace" });
        var search = example.GetByRole(AriaRole.Searchbox, new() { Name = "Find a workspace" });

        await Expect(outerSelect).ToHaveCSSAsync("color-scheme", "light");
        var pageAppearance = await ReadAppearanceAsync(outerSelect);
        await localSelect.PressAsync("ArrowDown");
        await Expect(list).ToBeVisibleAsync();
        await Expect(search).ToBeFocusedAsync();
        await Expect(list).ToHaveCSSAsync("color-scheme", "dark");
        Assert.Equal(await ReadAppearanceAsync(localSelect), await ReadAppearanceAsync(list));
        Assert.NotEqual(pageAppearance.Surface, (await ReadAppearanceAsync(list)).Surface);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(localSelect).ToBeFocusedAsync();

        await example.GetByRole(AriaRole.Button, new() { Name = "Switch appearance in 4 seconds" }).PressAsync("Enter");
        await localSelect.PressAsync("ArrowDown");
        await Expect(search).ToBeFocusedAsync();
        await search.FillAsync("Studio");
        await Expect(list.GetByRole(AriaRole.Option, new() { Name = "Studio", Exact = true })).ToBeVisibleAsync();
        await Expect(list.GetByRole(AriaRole.Option)).ToHaveCountAsync(1);
        var before = await ReadAppearanceAsync(list);
        Assert.Equal("dark", before.Scheme);

        await Expect(list).ToHaveCSSAsync("color-scheme", "light");
        var after = await ReadAppearanceAsync(list);
        Assert.Equal(await ReadAppearanceAsync(localSelect), after);
        Assert.NotEqual(before.Surface, after.Surface);
        Assert.NotEqual(before.ControlHeight, after.ControlHeight);
        Assert.Equal(pageAppearance, await ReadAppearanceAsync(outerSelect));
        await Expect(localSelect).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(search).ToHaveValueAsync("Studio");
        await Expect(search).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(list).ToHaveCountAsync(0);
        await Expect(localSelect).ToBeFocusedAsync();
        Assert.Equal("0", before.Glass);
        Assert.Equal("1", after.Glass);
    }

    [Theory]
    [InlineData("Single choice")]
    [InlineData("Multiple choices")]
    [InlineData("Suggest a choice")]
    public async Task OpenOptionListFollowsItsSelectorInstanceOverrides(string label)
    {
        BeginBrowserGateTest(label.Replace(' ', '-'));
        var fixture = new Uri(new Uri(server.Urls.Root()), "test/selector-overrides");
        await Page.GotoAsync(fixture.ToString());
        await Expect(Page.GetByText("Selector overrides active")).ToBeVisibleAsync();
        var trigger = Page.GetByRole(AriaRole.Combobox, new() { Name = label, Exact = true });
        var neighbour = Page.GetByRole(AriaRole.Combobox, new() { Name = "Neighbouring choice" });
        var neighbourAppearance = await ReadAppearanceAsync(neighbour);
        Assert.Equal("1", neighbourAppearance.Glass);
        Assert.Equal("2.25rem", neighbourAppearance.ControlHeight);

        await trigger.PressAsync("ArrowDown");
        var list = Page.GetByRole(AriaRole.Listbox);
        await Expect(list.GetByRole(AriaRole.Option, new() { Name = "Studio" })).ToBeVisibleAsync();
        await Expect(trigger).ToBeFocusedAsync();
        var overridden = await ReadAppearanceAsync(trigger);
        Assert.Equal("0", overridden.Glass);
        Assert.Equal("2.75rem", overridden.ControlHeight);
        Assert.Equal(overridden, await ReadAppearanceAsync(list));

        await Page.Keyboard.PressAsync("F2");
        await Expect(Page.GetByText("Selector overrides removed")).ToBeVisibleAsync();
        await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(list).ToBeVisibleAsync();
        await Expect(trigger).ToBeFocusedAsync();
        Assert.Equal(neighbourAppearance, await ReadAppearanceAsync(trigger));
        Assert.Equal(neighbourAppearance, await ReadAppearanceAsync(list));
        Assert.Equal(neighbourAppearance, await ReadAppearanceAsync(neighbour));

        await Page.Keyboard.PressAsync("Escape");
        await Expect(list).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData("ltr")]
    [InlineData("rtl")]
    public async Task CalendarAndPeriodMenuFollowLiveThemeAndDismissInsideOutAtTheViewportEdge(string direction)
    {
        BeginBrowserGateTest(direction);
        const int viewportWidth = 960;
        const int viewportHeight = 720;
        await Page.SetViewportSizeAsync(viewportWidth, viewportHeight);
        var example = await OpenExampleAsync();
        await example.EvaluateAsync("(section, direction) => section.dir = direction", direction);
        var date = example.GetByRole(AriaRole.Combobox, new() { Name = "Review date" });
        await date.EvaluateAsync(
            """
            input => {
                Object.assign(input.style, {
                    position: 'fixed',
                    insetBlockEnd: '16px',
                    insetInlineStart: '24px',
                    inlineSize: '160px',
                    zIndex: '10'
                });
            }
            """);

        await example.GetByRole(AriaRole.Button, new() { Name = "Switch appearance in 4 seconds" }).PressAsync("Enter");
        await date.PressAsync("ArrowDown");
        var calendar = example.GetByRole(AriaRole.Dialog, new() { Name = "Choose a date" });
        await Expect(calendar).ToBeVisibleAsync();
        await Expect(calendar).ToHaveCSSAsync("backdrop-filter", "none");
        var month = calendar.GetByRole(AriaRole.Combobox, new() { Name = "Month" });
        await month.PressAsync("ArrowDown");
        var periods = calendar.GetByRole(AriaRole.Listbox, new() { Name = "Month" });
        await Expect(periods).ToBeVisibleAsync();
        await Expect(month).ToBeFocusedAsync();
        var activeMonth = await month.GetAttributeAsync("aria-activedescendant");
        Assert.False(string.IsNullOrWhiteSpace(activeMonth));

        var before = await AssertCalendarPlacementAsync();
        Assert.Equal("dark", before.Scheme);

        await Expect(periods).ToHaveCSSAsync("color-scheme", "light");
        await Expect(calendar).ToHaveCSSAsync("backdrop-filter", new Regex(@"blur\("));
        var after = await AssertCalendarPlacementAsync();
        Assert.Equal("light", after.Scheme);
        Assert.NotEqual(before.Surface, after.Surface);
        Assert.NotEqual(before.ControlHeight, after.ControlHeight);
        await Expect(month).ToHaveAttributeAsync("aria-activedescendant", activeMonth!);
        await Expect(month).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Expect(periods).ToHaveCountAsync(0);
        await Expect(calendar).ToBeVisibleAsync();
        await Expect(month).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(calendar).ToHaveCountAsync(0);
        await Expect(date).ToBeFocusedAsync();
        Assert.Equal("0", before.Glass);
        Assert.Equal("1", after.Glass);

        async Task<Appearance> AssertCalendarPlacementAsync()
        {
            await Page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
            // The scheduled density change can fall between two Playwright calls.
            // Read all three appearances and both rectangles in the same frame.
            var states = await ReadStatesAsync(date.Or(calendar).Or(periods));
            var triggerBox = Assert.Single(states, state => state.Role == "combobox");
            var calendarBox = Assert.Single(states, state => state.Role == "dialog");
            var menu = Assert.Single(states, state => state.Role == "listbox");
            Assert.Equal(menu.Appearance, triggerBox.Appearance);
            Assert.Equal(menu.Appearance, calendarBox.Appearance);
            Assert.True(calendarBox.Width > triggerBox.Width, "The calendar must distinguish inline-start from inline-end.");
            Assert.InRange(triggerBox.Y - calendarBox.Y - calendarBox.Height, 2, 6);
            Assert.InRange(calendarBox.X, 0, viewportWidth - calendarBox.Width);
            Assert.InRange(calendarBox.Y, 0, viewportHeight - calendarBox.Height);
            var triggerStart = direction == "rtl" ? triggerBox.X + triggerBox.Width : triggerBox.X;
            var calendarStart = direction == "rtl" ? calendarBox.X + calendarBox.Width : calendarBox.X;
            Assert.InRange(Math.Abs(triggerStart - calendarStart), 0, 2);
            return menu.Appearance;
        }
    }

    [Fact]
    public async Task ChineseExampleUsesLocalizedFieldAndOptionNames()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.Chinese));
        var example = Page.GetByRole(AriaRole.Region, new() { Name = "主题作用域内的锚定浮层" });
        var workspace = example.GetByRole(AriaRole.Combobox, new() { Name = "局部工作区" });
        var reviewDate = example.GetByRole(AriaRole.Combobox, new() { Name = "评审日期" });
        await Expect(reviewDate).ToBeVisibleAsync();
        await workspace.PressAsync("ArrowDown");
        var list = example.GetByRole(AriaRole.Listbox, new() { Name = "局部工作区" });
        await Expect(list.GetByRole(AriaRole.Option, new() { Name = "工作室" })).ToBeVisibleAsync();
        await Expect(example.GetByRole(AriaRole.Searchbox, new() { Name = "查找工作区" })).ToBeFocusedAsync();
    }

    private async Task<ILocator> OpenExampleAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        var example = Page.GetByRole(AriaRole.Region, new() { Name = "Scoped anchored overlays" });
        await Expect(example).ToBeVisibleAsync(new() { Timeout = 3_000 });
        return example;
    }

    private static async Task<Appearance> ReadAppearanceAsync(ILocator locator) =>
        Assert.Single(await ReadStatesAsync(locator)).Appearance;

    private static Task<OverlayState[]> ReadStatesAsync(ILocator locator) =>
        locator.EvaluateAllAsync<OverlayState[]>(
            """
            elements => elements.map(element => {
                const style = getComputedStyle(element);
                const rect = element.getBoundingClientRect();
                return {
                    Role: element.getAttribute('role'),
                    Appearance: {
                        Scheme: style.colorScheme,
                        Surface: style.getPropertyValue('--bzs-surface-overlay').trim(),
                        ControlHeight: style.getPropertyValue('--bzs-control-height').trim(),
                        Glass: style.getPropertyValue('--bzs-glass-enabled').trim()
                    },
                    X: rect.x, Y: rect.y, Width: rect.width, Height: rect.height
                };
            })
            """);

    private sealed class OverlayState
    {
        public string? Role { get; init; }
        public required Appearance Appearance { get; init; }
        public double X { get; init; }
        public double Y { get; init; }
        public double Width { get; init; }
        public double Height { get; init; }
    }

    private sealed record Appearance
    {
        public required string Scheme { get; init; }
        public required string Surface { get; init; }
        public required string ControlHeight { get; init; }
        public required string Glass { get; init; }
    }
}
