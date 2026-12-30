using Bzs.Blazor.Site.Client;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class AccessibilityGateTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task AutoCatalogCompleteStateHasNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.RenderMode("auto", DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("render-mode-auto-runtime-readiness"))
            .ToHaveTextAsync("Interactive runtime ready");

        await Page.GetByTestId("render-mode-auto-counter").ClickAsync();
        await Page.GetByTestId("render-mode-auto-work-item").FillAsync("Lighting review");
        await Page.GetByTestId("render-mode-auto-save").ClickAsync();
        await Expect(Page.GetByTestId("render-mode-auto-form-status"))
            .ToHaveTextAsync("Saved Lighting review.");

        await Page.GetByTestId("render-mode-auto-tabs")
            .GetByRole(AriaRole.Tab, new() { Name = "Details" })
            .ClickAsync();
        await Page.GetByTestId("render-mode-auto-open-controlled-dialog").ClickAsync();
        await Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled catalog dialog" })
            .GetByTestId("render-mode-auto-complete-controlled-dialog")
            .ClickAsync();
        await Page.GetByTestId("render-mode-auto-open-drawer").ClickAsync();
        await Page.GetByRole(AriaRole.Dialog, new() { Name = "Catalog drawer" })
            .GetByTestId("render-mode-auto-close-drawer")
            .ClickAsync();
        await Page.GetByTestId("render-mode-auto-open-service-dialog").ClickAsync();
        var serviceDialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Catalog service dialog" });
        await serviceDialog.GetByTestId("service-dialog-complete").ClickAsync();
        await Expect(serviceDialog).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId("render-mode-auto-service-dialog-status"))
            .ToHaveTextAsync("Completed: true");
        await Page.GetByTestId("render-mode-auto-show-toast").ClickAsync();
        await Expect(Page.GetByTestId("render-mode-auto-overlay-host"))
            .ToContainTextAsync("Catalog toast");

        await AssertNoCriticalOrSeriousAxeViolationsAsync("Interactive Auto catalog complete state");
    }

    [Fact]
    public async Task InvalidFormStateHasNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();

        var workEmail = Page.GetByLabel("Work email");
        await workEmail.FillAsync("not-an-email");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }).ClickAsync();
        await Expect(workEmail).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(Page.GetByText("Enter a valid work email.")).ToBeVisibleAsync();

        await AssertNoCriticalOrSeriousAxeViolationsAsync("invalid form state");
    }

    [Fact]
    public async Task OpenDatePickerStateHasNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.Chinese));
        await Expect(Page.GetByText("交互运行时已就绪")).ToBeVisibleAsync();

        var input = Page.GetByRole(AriaRole.Combobox, new() { Name = "交付日期" });
        await input.FocusAsync();
        await input.PressAsync("ArrowDown");
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "选择日期" });
        await Expect(dialog).ToBeVisibleAsync();

        var month = dialog.GetByRole(AriaRole.Combobox, new() { Name = "月份" });
        await month.PressAsync("ArrowDown");
        await Expect(dialog.GetByRole(AriaRole.Listbox, new() { Name = "月份" })).ToBeVisibleAsync();

        await AssertNoCriticalOrSeriousAxeViolationsAsync("open date picker with month listbox state");
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task DialogTextRemainsReadableDuringEntry(string theme)
    {
        BeginBrowserGateTest(theme);
        await Page.AddInitScriptAsync($"localStorage.setItem('bzs-demo-theme-mode', '{theme}');");
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("overlays-runtime-status")).ToHaveTextAsync("Interactive runtime ready");
        var host = Page.GetByTestId("demo-global-theme-provider");
        await Expect(host).ToHaveAttributeAsync("data-bzs-theme", theme);
        // Extend the entry so a slow host still samples the requested point.
        await host.EvaluateAsync("host => host.style.setProperty('--bzs-motion-dialog', '20s')");
        await Page.GetByTestId("open-controlled-dialog").ClickAsync();
        var panel = Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" });
        await Expect(panel).ToBeVisibleAsync();
        await PauseEntryAtQuarterAsync(panel);
        await AssertNoCriticalOrSeriousAxeViolationsAsync($"dialog entry in {theme} mode");
    }

    [Fact]
    public async Task OpenDialogStateHasNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("overlays-runtime-status"))
            .ToHaveTextAsync("Interactive runtime ready");

        await Page.GetByTestId("open-controlled-dialog").ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" }))
            .ToBeVisibleAsync();

        await AssertNoCriticalOrSeriousAxeViolationsAsync("open controlled dialog state");
    }

    [Fact]
    public async Task TabsStateHasNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("tabs-runtime-status"))
            .ToHaveTextAsync("Interactive runtime ready");

        await Page.GetByTestId("automatic-tabs")
            .GetByRole(AriaRole.Tab, new() { Name = "Activity" })
            .ClickAsync();
        await Expect(Page.GetByTestId("automatic-selection")).ToHaveTextAsync("Selected: activity");

        await AssertNoCriticalOrSeriousAxeViolationsAsync("tabs state");
    }

    [Fact]
    public async Task ProductivityExpandedStatesHaveNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Productivity, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Table, new() { Name = "Review queue" })
            .Locator("tbody tr")).ToHaveCountAsync(5);

        var owner = Page.GetByTestId("productivity-owner");
        await owner.FillAsync("Alicia");
        await Expect(Page.GetByRole(AriaRole.Option, new() { Name = "Alicia Santos" }))
            .ToBeVisibleAsync();
        await AssertNoCriticalOrSeriousAxeViolationsAsync("open Productivity autocomplete");
        await Page.GetByRole(AriaRole.Option, new() { Name = "Alicia Santos" }).ClickAsync();

        // A normal axe run can miss the first frames of a short dropdown animation.
        await Page.GetByTestId("demo-global-theme-provider")
            .EvaluateAsync("host => host.style.setProperty('--bzs-motion-dropdown', '20s')");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Open review actions" }).ClickAsync();
        var menu = Page.GetByRole(AriaRole.Menu, new() { Name = "Review actions" });
        await Expect(menu).ToBeVisibleAsync();
        await PauseEntryAtQuarterAsync(menu);
        await AssertNoCriticalOrSeriousAxeViolationsAsync("Productivity menu during entry");
        await menu.EvaluateAsync("""
            element => element.getAnimations()
                .filter(animation => animation instanceof CSSAnimation)
                .forEach(animation => animation.finish())
            """);
        await AssertNoCriticalOrSeriousAxeViolationsAsync("open Productivity menu");
    }

    [Fact]
    public async Task ReleaseAnnouncementStatesHaveNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));

        await Page.GetByTestId("demo-release-trigger").ClickAsync();
        var dialog = Page.GetByRole(
            AriaRole.Dialog,
            new() { Name = DemoReleases.LatestDialogTitle(isChinese: false), Exact = true });
        await Expect(dialog).ToBeVisibleAsync();
        await AssertNoCriticalOrSeriousAxeViolationsAsync("open release announcement dialog");

        await dialog.GetByRole(AriaRole.Link, new() { Name = "View all releases", Exact = true })
            .ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId("releases-page")).ToBeVisibleAsync();
        await AssertNoCriticalOrSeriousAxeViolationsAsync("release announcement history");
    }

    [Fact]
    public async Task ResponsiveNavigationDrawerStatesHaveNoCriticalOrSeriousAxeViolations()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(390, 844);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));

        var drawer = Page.Locator("#layout-navigation-drawer");
        var close = Page.GetByRole(AriaRole.Button, new() { Name = "Close navigation" });
        await Expect(close).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Navigation, new() { Name = "Workspace navigation" }))
            .ToBeVisibleAsync();
        await AssertNoCriticalOrSeriousAxeViolationsAsync("open responsive navigation drawer");

        await close.ClickAsync();
        var toggle = Page.Locator("#layout-drawer-toggle");
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(drawer).ToHaveAttributeAsync("aria-hidden", "true");
        await AssertNoCriticalOrSeriousAxeViolationsAsync("closed responsive navigation drawer");
    }

    [Fact]
    public async Task ForcedColorsPreservesFocusBordersAndPageWidth()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new BrowserNewContextOptions
        {
            ForcedColors = ForcedColors.Active,
            ViewportSize = new ViewportSize { Width = 1280, Height = 900 },
        });

        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await page.GetByText("Interactive runtime ready").WaitForAsync();
        Assert.True(await page.EvaluateAsync<bool>("() => matchMedia('(forced-colors: active)').matches"));

        var workEmail = page.GetByLabel("Work email");
        await workEmail.FocusAsync();
        await Expect(workEmail).ToBeFocusedAsync();
        Assert.True(await HasVisibleFocusAsync(workEmail));
        Assert.True(await HasBorderAsync(workEmail));
        await AssertNoHorizontalPageOverflowAsync(page, "forced-colors forms");

        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await page.GetByTestId("tabs-runtime-status").WaitForAsync();
        var overview = page.GetByTestId("automatic-tabs")
            .GetByRole(AriaRole.Tab, new() { Name = "Overview" });
        await overview.FocusAsync();
        await overview.PressAsync("ArrowRight");
        var activity = page.GetByTestId("automatic-tabs")
            .GetByRole(AriaRole.Tab, new() { Name = "Activity" });
        await Expect(activity).ToBeFocusedAsync();
        Assert.True(await HasVisibleFocusAsync(activity));
        Assert.True(await HasBorderAsync(activity));
        await AssertNoHorizontalPageOverflowAsync(page, "forced-colors tabs");

        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Productivity, DemoDestinationUrls.English));
        await page.GetByRole(AriaRole.Table, new() { Name = "Review queue" })
            .Locator("tbody tr")
            .WaitForAsync();
        var tooltipTrigger = page.GetByTestId("productivity-tooltip-trigger");
        await tooltipTrigger.FocusAsync();
        await Expect(tooltipTrigger).ToBeFocusedAsync();
        Assert.True(await HasVisibleFocusAsync(tooltipTrigger));
        await Expect(page.GetByRole(AriaRole.Tooltip)).ToBeVisibleAsync();
        Assert.True(await HasBorderAsync(page.GetByRole(AriaRole.Tooltip)));
        await AssertNoHorizontalPageOverflowAsync(page, "forced-colors productivity");
    }

    [Fact]
    public async Task TwoHundredPercentReflowEquivalentAvoidsOverflowAndInteractiveControlOverlap()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync(
            "localStorage.setItem('bzs-demo-sidebar-collapsed', '1')");
        await SetTwoHundredPercentReflowEquivalentViewportAsync(Page);

        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        await AssertFitsAtTwoHundredPercentReflowEquivalentAsync(Page, "forms");

        var schedule = Page.GetByRole(AriaRole.Region, new() { Name = "Scheduling fields" });
        var saveAvailability = schedule.GetByRole(AriaRole.Button, new() { Name = "Save availability" });
        await Expect(saveAvailability).ToBeHiddenAsync();
        await schedule.GetByText("Edit a schedule", new() { Exact = true }).ClickAsync();
        await Expect(saveAvailability).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Main).EvaluateAsync("main => main.scrollTop = 0");
        await AssertFitsAtTwoHundredPercentReflowEquivalentAsync(Page, "forms with the schedule expanded");

        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("tabs-runtime-status"))
            .ToHaveTextAsync("Interactive runtime ready");
        await AssertFitsAtTwoHundredPercentReflowEquivalentAsync(Page, "tabs");

        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("overlays-runtime-status"))
            .ToHaveTextAsync("Interactive runtime ready");
        await AssertFitsAtTwoHundredPercentReflowEquivalentAsync(Page, "overlays");

        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Productivity, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Table, new() { Name = "Review queue" })
            .Locator("tbody tr")).ToHaveCountAsync(5);
        await AssertFitsAtTwoHundredPercentReflowEquivalentAsync(Page, "productivity");
    }

    [Theory]
    [InlineData("Pixel 5")]
    [InlineData("iPhone 13")]
    public async Task MobileCatalogFormsAndTabsNavigateAndRemainInteractive(string deviceName)
    {
        BeginBrowserGateTest(deviceName);
        var page = await NewObservedPageAsync(Playwright.Devices[deviceName]);

        await page.GotoAsync(server.Urls.RenderMode("auto", DemoDestinationUrls.English));
        await page.GetByTestId("render-mode-auto-runtime-readiness").WaitForAsync();
        await page.GetByTestId("render-mode-auto-counter").ClickAsync();
        await Expect(page.GetByTestId("render-mode-auto-counter"))
            .ToHaveTextAsync("Interaction count: 1");
        await AssertNoHorizontalPageOverflowAsync(page, $"{deviceName} Interactive Auto catalog");

        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await page.GetByText("Interactive runtime ready").WaitForAsync();
        var workEmail = page.GetByLabel("Work email");
        await workEmail.FillAsync("not-an-email");
        await page.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }).ClickAsync();
        await Expect(workEmail).ToHaveAttributeAsync("aria-invalid", "true");
        await AssertNoHorizontalPageOverflowAsync(page, $"{deviceName} forms");

        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await page.GetByTestId("tabs-runtime-status").WaitForAsync();
        var overview = page.GetByTestId("automatic-tabs")
            .GetByRole(AriaRole.Tab, new() { Name = "Overview" });
        await Expect(overview).ToHaveAttributeAsync("aria-selected", "true");
        await page.GetByTestId("automatic-tabs")
            .GetByRole(AriaRole.Tab, new() { Name = "Activity" })
            .ClickAsync();
        await Expect(page.GetByTestId("automatic-selection")).ToHaveTextAsync("Selected: activity");
        await AssertNoHorizontalPageOverflowAsync(page, $"{deviceName} tabs");

        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Productivity, DemoDestinationUrls.English));
        await Expect(page.GetByRole(AriaRole.Table, new() { Name = "Review queue" })
            .Locator("tbody tr")).ToHaveCountAsync(5);
        var tooltipTrigger = page.GetByTestId("productivity-tooltip-trigger");
        await tooltipTrigger.TapAsync();
        await Expect(page.GetByRole(AriaRole.Tooltip)).ToBeVisibleAsync();
        await tooltipTrigger.TapAsync();
        await Expect(page.GetByRole(AriaRole.Tooltip)).ToHaveCountAsync(0);
        await AssertNoHorizontalPageOverflowAsync(page, $"{deviceName} productivity");
    }

    [Fact]
    public async Task ProductivityHonorsReducedMotionAndRtlKeyboardInteraction()
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Productivity, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Table, new() { Name = "Review queue" })
            .Locator("tbody tr")).ToHaveCountAsync(5);
        Assert.True(await Page.EvaluateAsync<bool>(
            "() => matchMedia('(prefers-reduced-motion: reduce)').matches"));

        var tooltipTrigger = Page.GetByTestId("productivity-tooltip-trigger");
        await tooltipTrigger.FocusAsync();
        var tooltip = Page.GetByRole(AriaRole.Tooltip);
        await Expect(tooltip).ToBeVisibleAsync();
        Assert.Equal(
            "0s",
            await tooltip.EvaluateAsync<string>("element => getComputedStyle(element).transitionDuration"));
        await Page.Keyboard.PressAsync("Escape");

        await Page.EvaluateAsync("() => document.documentElement.dir = 'rtl'");
        var menuTrigger = Page.GetByRole(AriaRole.Button, new() { Name = "Open review actions" });
        await menuTrigger.FocusAsync();
        await menuTrigger.PressAsync("Enter");
        var firstMenuItem = Page.GetByRole(AriaRole.Menuitem, new() { Name = "Mark ready" });
        await Expect(firstMenuItem).ToBeFocusedAsync();
        await firstMenuItem.PressAsync("ArrowDown");
        await Expect(Page.GetByRole(AriaRole.Menuitem, new() { Name = "Assign reviewer" }))
            .ToBeFocusedAsync();
        await AssertNoHorizontalPageOverflowAsync(Page, "RTL productivity");
    }

    private static async Task PauseEntryAtQuarterAsync(ILocator panel)
    {
        var sampled = await panel.EvaluateAsync<bool>("""
            element => {
                const entry = element.getAnimations().filter(animation => animation instanceof CSSAnimation);
                for (const animation of entry) {
                    animation.pause();
                    animation.currentTime = animation.effect.getTiming().duration / 4;
                }
                return entry.length > 0;
            }
            """);
        Assert.True(sampled, "Expected to observe a panel entry animation.");
    }

    private async Task AssertNoCriticalOrSeriousAxeViolationsAsync(string state)
    {
        var axeResult = await Page.RunAxe();
        var violations = axeResult.Violations
            .Where(violation => string.Equals(violation.Impact, "critical", StringComparison.OrdinalIgnoreCase)
                || string.Equals(violation.Impact, "serious", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        Assert.True(
            violations.Length == 0,
            $"axe found critical or serious violations for {state}:{Environment.NewLine}{FormatAxeViolations(violations)}");
    }

    private static async Task SetTwoHundredPercentReflowEquivalentViewportAsync(IPage page)
    {
        // Playwright cannot control browser-level zoom. A 640 CSS-pixel viewport has the
        // same effective layout width as a 1280-pixel viewport at 200% zoom, exercising
        // the reflow behavior without relying on non-user CSS zoom.
        const int desktopViewportWidth = 1280;
        const int reflowEquivalentViewportWidth = desktopViewportWidth / 2;
        const int viewportHeight = 900;

        await page.SetViewportSizeAsync(reflowEquivalentViewportWidth, viewportHeight);
        var viewportWidth = await page.EvaluateAsync<int>("() => window.innerWidth");

        Assert.Equal(reflowEquivalentViewportWidth, viewportWidth);
    }

    private static async Task AssertFitsAtTwoHundredPercentReflowEquivalentAsync(IPage page, string state)
    {
        await AssertNoHorizontalPageOverflowAsync(page, $"{state} at 200% reflow-equivalent viewport");
        var overlaps = await GetUnexpectedInteractiveOverlapsAsync(page);
        Assert.True(
            overlaps.Length == 0,
            $"Unexpected interactive control overlap in {state} at 200% reflow-equivalent viewport:{Environment.NewLine}{string.Join(Environment.NewLine, overlaps)}");
    }

    private static async Task AssertNoHorizontalPageOverflowAsync(IPage page, string state)
    {
        var hasHorizontalOverflow = await page.EvaluateAsync<bool>(
            "() => document.documentElement.scrollWidth > document.documentElement.clientWidth");

        Assert.False(hasHorizontalOverflow, $"{state} has horizontal page overflow.");
    }

    private static Task<bool> HasVisibleFocusAsync(ILocator locator) =>
        locator.EvaluateAsync<bool>(
            "element => { const style = getComputedStyle(element); return style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0; }");

    private static Task<bool> HasBorderAsync(ILocator locator) =>
        locator.EvaluateAsync<bool>(
            "element => { const style = getComputedStyle(element); return parseFloat(style.borderTopWidth) > 0 || parseFloat(style.borderInlineEndWidth) > 0; }");

    private static Task<string[]> GetUnexpectedInteractiveOverlapsAsync(IPage page) =>
        page.EvaluateAsync<string[]>(
            """
            () => {
                const controls = [...document.querySelectorAll('button, input:not([type="hidden"]), select, textarea, [role="tab"]')]
                    .filter(element => {
                        const style = getComputedStyle(element);
                        const rect = element.getBoundingClientRect();
                        return style.display !== 'none'
                            && style.visibility !== 'hidden'
                            && !element.closest('[inert]')
                            && rect.width > 0
                            && rect.height > 0;
                    })
                    .map(element => ({
                        element,
                        rect: element.getBoundingClientRect(),
                        label: element.getAttribute('aria-label')
                            || element.textContent.trim().replace(/\s+/g, ' ').slice(0, 80)
                            || element.id
                            || element.tagName.toLowerCase(),
                    }));

                const overlaps = [];
                const isReservedInlineOverlay = (owner, overlay) => {
                    const ownerId = owner.element.getAttribute('data-bzs-inline-overlay-owner');
                    if (!ownerId || overlay.element.getAttribute('data-bzs-inline-overlay-for') !== ownerId) {
                        return false;
                    }

                    if (owner.element.parentElement !== overlay.element.parentElement) {
                        return false;
                    }

                    const ownerStyle = getComputedStyle(owner.element);
                    const overlayStyle = getComputedStyle(overlay.element);
                    if (overlayStyle.position !== 'absolute') {
                        return false;
                    }

                    const reservedInlineEnd = parseFloat(ownerStyle.paddingInlineEnd) || 0;
                    if (reservedInlineEnd + 1 < overlay.rect.width) {
                        return false;
                    }

                    const fitsBlock = overlay.rect.top >= owner.rect.top - 1
                        && overlay.rect.bottom <= owner.rect.bottom + 1;
                    const fitsInlineEnd = ownerStyle.direction === 'rtl'
                        ? overlay.rect.left >= owner.rect.left - 1
                            && overlay.rect.right <= owner.rect.left + reservedInlineEnd + 1
                        : overlay.rect.left >= owner.rect.right - reservedInlineEnd - 1
                            && overlay.rect.right <= owner.rect.right + 1;
                    return fitsBlock && fitsInlineEnd;
                };

                for (let first = 0; first < controls.length; first += 1) {
                    for (let second = first + 1; second < controls.length; second += 1) {
                        const a = controls[first];
                        const b = controls[second];
                        if (a.element.contains(b.element) || b.element.contains(a.element)) {
                            continue;
                        }

                        if (isReservedInlineOverlay(a, b) || isReservedInlineOverlay(b, a)) {
                            continue;
                        }

                        const overlapWidth = Math.min(a.rect.right, b.rect.right) - Math.max(a.rect.left, b.rect.left);
                        const overlapHeight = Math.min(a.rect.bottom, b.rect.bottom) - Math.max(a.rect.top, b.rect.top);
                        if (overlapWidth > 1 && overlapHeight > 1) {
                            overlaps.push(`${a.label} overlaps ${b.label}`);
                        }
                    }
                }

                return overlaps.slice(0, 10);
            }
            """);

    private static string FormatAxeViolations(IEnumerable<Deque.AxeCore.Commons.AxeResultItem> violations) =>
        string.Join(
            Environment.NewLine,
            violations.Select(violation =>
                $"{violation.Impact} {violation.Id}: {violation.Help}{Environment.NewLine}"
                + string.Join(
                    Environment.NewLine,
                    violation.Nodes.Select(node => $"  node: {string.Join(", ", node.Target)}{Environment.NewLine}  html: {node.Html}"))));
}
