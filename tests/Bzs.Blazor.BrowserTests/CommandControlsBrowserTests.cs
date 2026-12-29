using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class CommandControlsServerTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task KeyboardCommandsRespectAcceptedStateAndCleanUpWhenNavigating()
    {
        BeginBrowserGateTest();
        await CommandControlsBrowserChecks.KeyboardAsync(Page, server.Urls, applyStylePolicy: false);
        AssertNoUnexpectedBrowserErrors("server command keyboard flow");
    }

    [Fact]
    public async Task ChineseTouchCommandsKeepSizedTargetsAndIndependentDisabledStates()
    {
        BeginBrowserGateTest();
        var touch = await NewObservedPageAsync(new() { HasTouch = true, ViewportSize = new() { Width = 410, Height = 770 } });
        await CommandControlsBrowserChecks.TouchAsync(touch, server.Urls, applyStylePolicy: false);
        AssertNoUnexpectedBrowserErrors("server command touch flow");
    }

    [Fact]
    public async Task OpenCommandsHaveNoSeriousAccessibilityViolationsInEitherScheme()
    {
        BeginBrowserGateTest();
        var auditPage = await NewObservedPageAsync(new() { BypassCSP = true });
        await CommandControlsBrowserChecks.AccessibilityAsync(auditPage, server.Urls);
        AssertNoUnexpectedBrowserErrors("server command accessibility");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class CommandControlsStandaloneTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task KeyboardCommandsRespectAcceptedStateAndCleanUpWhenNavigating()
    {
        BeginBrowserGateTest();
        await CommandControlsBrowserChecks.KeyboardAsync(Page, server.Urls, applyStylePolicy: true);
        AssertNoUnexpectedBrowserErrors("standalone command keyboard flow");
    }

    [Fact]
    public async Task ChineseTouchCommandsKeepSizedTargetsAndIndependentDisabledStates()
    {
        BeginBrowserGateTest();
        var touch = await NewObservedPageAsync(new() { HasTouch = true, ViewportSize = new() { Width = 410, Height = 770 } });
        await CommandControlsBrowserChecks.TouchAsync(touch, server.Urls, applyStylePolicy: true);
        AssertNoUnexpectedBrowserErrors("standalone command touch flow");
    }

    [Fact]
    public async Task OpenCommandsHaveNoSeriousAccessibilityViolationsInEitherScheme()
    {
        BeginBrowserGateTest();
        var auditPage = await NewObservedPageAsync(new() { BypassCSP = true });
        await CommandControlsBrowserChecks.AccessibilityAsync(auditPage, server.Urls);
        AssertNoUnexpectedBrowserErrors("standalone command accessibility");
    }
}

internal static class CommandControlsBrowserChecks
{
    private static ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);

    internal static async Task KeyboardAsync(IPage page, DemoDestinationUrls urls, bool applyStylePolicy)
    {
        var url = urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English);
        await page.SetViewportSizeAsync(560, 800);
        await CommandControlsOverlayChecks.OpenWithStylePolicyAsync(page, url, applyStylePolicy);
        await EnlargeTextAsync(page);
        var region = page.GetByRole(AriaRole.Region, new() { Name = "Report commands", Exact = true });
        var group = region.GetByRole(AriaRole.Group, new() { Name = "Report action group", Exact = true });
        var link = group.GetByRole(AriaRole.Link, new() { Name = "View design foundation", Exact = true });
        var refresh = group.GetByRole(AriaRole.Button, new() { Name = "Refresh report", Exact = true });
        var primary = group.GetByRole(AriaRole.Button, new() { Name = "Save current draft", Exact = true });
        var more = group.GetByRole(AriaRole.Button, new() { Name = "More save options", Exact = true });
        var menu = group.GetByRole(AriaRole.Menu, new() { Name = "More save options", Exact = true });
        var status = region.GetByRole(AriaRole.Status);
        await Expect(region.GetByRole(AriaRole.Heading, new() { Name = "Report commands", Level = 2 })).ToBeVisibleAsync();
        await Expect(region.GetByRole(AriaRole.Heading, new() { Name = "Example settings", Level = 3 })).ToBeVisibleAsync();
        await Expect(refresh).ToBeEnabledAsync();
        await Expect(group.GetByRole(AriaRole.Button, new() { Name = "Discard report" })).ToBeDisabledAsync();

        await link.FocusAsync();
        await page.Keyboard.PressAsync("Tab");
        await Expect(refresh).ToBeFocusedAsync();
        await Expect(refresh).ToHaveCSSAsync("outline-style", "solid");
        await page.Keyboard.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync("Report refreshed. · 1");
        await page.Keyboard.PressAsync("Tab");
        await Expect(primary).ToBeFocusedAsync();
        await page.Keyboard.PressAsync("Space");
        await Expect(status).ToHaveTextAsync("Draft saved. · 2");
        await Expect(menu).ToHaveCountAsync(0);
        await page.Keyboard.PressAsync("Tab");
        await Expect(more).ToBeFocusedAsync();

        var decline = region.GetByRole(AriaRole.Checkbox, new() { Name = "Decline menu opening" });
        await decline.PressAsync("Space");
        await Expect(decline).ToBeCheckedAsync();
        await more.PressAsync("ArrowDown");
        await Expect(more).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(status).ToHaveTextAsync("Draft saved. · 2");
        await Expect(more).ToBeFocusedAsync();
        await decline.PressAsync("Space");
        await Expect(decline).Not.ToBeCheckedAsync();

        await more.PressAsync("ArrowDown");
        var first = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Save a copy" });
        var last = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Export preview" });
        await Expect(first).ToBeFocusedAsync();
        await first.PressAsync("ArrowDown");
        await Expect(last).ToBeFocusedAsync();
        await last.PressAsync("Escape");
        await Expect(more).ToBeFocusedAsync();
        await Expect(status).ToHaveTextAsync("Draft saved. · 2");

        await more.PressAsync("ArrowUp");
        await Expect(last).ToBeFocusedAsync();
        await last.PressAsync("Enter");
        await Expect(status).ToHaveTextAsync("Preview ready. · 3");
        await Expect(more).ToBeFocusedAsync();

        var density = region.GetByRole(AriaRole.Checkbox, new() { Name = "Comfortable density" });
        await AssertTargetsAsync(refresh, primary, more, compact: true);
        await density.PressAsync("Space");
        await Expect(density).ToBeCheckedAsync();
        await AssertTargetsAsync(refresh, primary, more, compact: false);
        await AssertSharedLightAsync(page, more, primary);
        await more.PressAsync("ArrowDown");
        await Expect(first).ToBeFocusedAsync();
        await Expect(menu).ToHaveCSSAsync("color-scheme", "dark");
        await CommandControlsOverlayChecks.AssertOnScreenAsync(page, menu);
        await first.PressAsync("Escape");
        await Expect(more).ToBeFocusedAsync();
        await region.GetByRole(AriaRole.Checkbox, new() { Name = "Light appearance" }).PressAsync("Space");
        await more.PressAsync("ArrowDown");
        await Expect(first).ToBeFocusedAsync();
        await Expect(menu).ToHaveCSSAsync("color-scheme", "light");
        await CommandControlsOverlayChecks.AssertStylePolicyAsync(page);

        await link.PressAsync("Enter");
        var destination = urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.English);
        await Assertions.Expect(page).ToHaveURLAsync(destination);
        await Expect(menu).ToHaveCountAsync(0);
        await page.GoBackAsync();
        await Expect(more).ToBeEnabledAsync();
        await more.PressAsync("ArrowDown");
        await Expect(first).ToBeFocusedAsync();
        await first.PressAsync("Escape");
        await Expect(more).ToBeFocusedAsync();
    }

    internal static async Task TouchAsync(IPage page, DemoDestinationUrls urls, bool applyStylePolicy)
    {
        var url = urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.Chinese);
        await CommandControlsOverlayChecks.OpenWithStylePolicyAsync(page, url, applyStylePolicy);
        await EnlargeTextAsync(page);
        var region = page.GetByRole(AriaRole.Region, new() { Name = "报告命令", Exact = true });
        var group = region.GetByRole(AriaRole.Group, new() { Name = "报告操作组", Exact = true });
        var refresh = group.GetByRole(AriaRole.Button, new() { Name = "刷新报告" });
        var primary = group.GetByRole(AriaRole.Button, new() { Name = "保存当前草稿" });
        var more = group.GetByRole(AriaRole.Button, new() { Name = "其他保存方式" });
        var menu = group.GetByRole(AriaRole.Menu, new() { Name = "其他保存方式" });
        var status = region.GetByRole(AriaRole.Status);
        await Expect(region.GetByRole(AriaRole.Heading, new() { Name = "报告命令", Level = 2 })).ToBeVisibleAsync();
        await Expect(primary).ToBeEnabledAsync();
        await AssertTargetsAsync(refresh, primary, more, compact: true);
        await region.GetByRole(AriaRole.Checkbox, new() { Name = "宽松密度" }).TapAsync();
        await AssertTargetsAsync(refresh, primary, more, compact: false);

        var disablePrimary = region.GetByRole(AriaRole.Checkbox, new() { Name = "禁用主操作" });
        await disablePrimary.TapAsync();
        await Expect(primary).ToBeDisabledAsync();
        await more.TapAsync();
        await Expect(menu).ToHaveCSSAsync("color-scheme", "dark");
        await CommandControlsOverlayChecks.AssertOnScreenAsync(page, menu);
        var copy = menu.GetByRole(AriaRole.Menuitem, new() { Name = "另存副本" });
        await Expect(menu.GetByRole(AriaRole.Menuitem, new() { Name = "发布报告" })).ToBeDisabledAsync();
        await copy.TapAsync();
        await Expect(status).ToHaveTextAsync("已保存副本。 · 1");
        await Expect(menu).ToHaveCountAsync(0);

        await disablePrimary.TapAsync();
        await region.GetByRole(AriaRole.Checkbox, new() { Name = "禁用菜单触发器" }).TapAsync();
        await Expect(more).ToBeDisabledAsync();
        await primary.TapAsync();
        await Expect(status).ToHaveTextAsync("已保存草稿。 · 2");
        await Expect(menu).ToHaveCountAsync(0);

        var overlays = page.GetByRole(AriaRole.Region, new() { Name = "命令浮层", Exact = true });
        await overlays.GetByRole(AriaRole.Button, new() { Name = "边缘提示" }).TapAsync();
        await Expect(overlays.GetByRole(AriaRole.Tooltip)).ToHaveTextAsync("使用键盘聚焦或轻触查看提示。");
        await CommandControlsOverlayChecks.AssertStylePolicyAsync(page);
    }

    internal static async Task AccessibilityAsync(IPage page, DemoDestinationUrls urls)
    {
        // axe injects a stylesheet. The keyboard and touch journeys check the strict policy separately.
        await page.GotoAsync(urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English));
        var region = page.GetByRole(AriaRole.Region, new() { Name = "Report commands", Exact = true });
        var more = region.GetByRole(AriaRole.Button, new() { Name = "More save options", Exact = true });
        var menu = region.GetByRole(AriaRole.Menu, new() { Name = "More save options", Exact = true });
        await more.ClickAsync();
        await Expect(menu).ToHaveCSSAsync("color-scheme", "dark");
        await CommandControlsOverlayChecks.AssertAccessibleAsync(region);
        await more.PressAsync("Escape");
        await Expect(menu).ToHaveCountAsync(0);
        await region.GetByRole(AriaRole.Checkbox, new() { Name = "Light appearance" }).CheckAsync();
        await more.ClickAsync();
        await Expect(menu).ToHaveCSSAsync("color-scheme", "light");
        await CommandControlsOverlayChecks.AssertAccessibleAsync(region);
    }

    private static Task EnlargeTextAsync(IPage page) =>
        page.EvaluateAsync("document.documentElement.style.fontSize = '20px'");

    private static async Task AssertTargetsAsync(ILocator refresh, ILocator primary, ILocator more, bool compact)
    {
        await Expect(refresh).ToHaveCSSAsync("min-height", compact ? "37.5px" : "47.5px");
        await Expect(primary).ToHaveCSSAsync("min-height", compact ? "45px" : "55px");
        var refreshBox = await refresh.BoundingBoxAsync();
        var primaryBox = await primary.BoundingBoxAsync();
        var moreBox = await more.BoundingBoxAsync();
        Assert.NotNull(refreshBox);
        Assert.NotNull(primaryBox);
        Assert.NotNull(moreBox);
        Assert.True(refreshBox.Width >= 24 && refreshBox.Height >= 24);
        Assert.True(moreBox.Width >= 24);
        Assert.InRange(Math.Abs(primaryBox.Height - moreBox.Height), 0, 1);
        Assert.InRange(Math.Abs(primaryBox.X + primaryBox.Width - moreBox.X), 0, 1);
    }

    private static async Task AssertSharedLightAsync(IPage page, ILocator more, ILocator primary)
    {
        await more.ScrollIntoViewIfNeededAsync();
        var box = await more.BoundingBoxAsync();
        Assert.NotNull(box);
        await page.Mouse.MoveAsync(box.X + 3, box.Y + box.Height / 2);
        foreach (var button in new[] { more, primary })
        {
            await button.EvaluateAsync("""
                button => new Promise((resolve, reject) => {
                    const deadline = performance.now() + 2000;
                    function check() {
                        if (Number(getComputedStyle(button).getPropertyValue('--bzs-light-power')) > 0) resolve();
                        else if (performance.now() > deadline) reject(new Error('The button did not catch the shared light.'));
                        else requestAnimationFrame(check);
                    }
                    check();
                })
                """);
        }
    }
}
