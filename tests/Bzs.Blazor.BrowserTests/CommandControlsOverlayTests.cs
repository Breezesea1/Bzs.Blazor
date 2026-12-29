using Bzs.Blazor.Demo.Client;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class CommandControlsOverlayServerTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task AnchoredCommandsKeepTheirScopeAndDismissInsideOut()
    {
        BeginBrowserGateTest();
        await CommandControlsOverlayChecks.RunAsync(
            Page, server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English));
        AssertNoUnexpectedBrowserErrors("server command overlays");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class CommandControlsOverlayStandaloneTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task AnchoredCommandsKeepTheirScopeAndDismissInsideOut()
    {
        BeginBrowserGateTest();
        await CommandControlsOverlayChecks.RunAsync(
            Page, server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English),
            applyStylePolicy: true);
        AssertNoUnexpectedBrowserErrors("standalone command overlays");
    }
}

internal static class CommandControlsOverlayChecks
{
    private static ILocatorAssertions Expect(ILocator locator) => Assertions.Expect(locator);

    internal static async Task RunAsync(IPage page, string url, bool applyStylePolicy = false)
    {
        await page.SetViewportSizeAsync(880, 760);
        await OpenWithStylePolicyAsync(page, url, applyStylePolicy);
        await Expect(page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();

        var example = page.GetByRole(AriaRole.Region, new() { Name = "Command overlays", Exact = true });
        var edgeHint = example.GetByRole(AriaRole.Button, new() { Name = "Edge hint", Exact = true });
        await edgeHint.ScrollIntoViewIfNeededAsync();
        await edgeHint.FocusAsync();
        var tip = example.GetByRole(AriaRole.Tooltip);
        await Expect(tip).ToHaveTextAsync("Focus or tap to read this hint.");
        await Expect(tip).ToHaveCSSAsync("color-scheme", "dark");
        await AssertOnScreenAsync(page, tip);
        await edgeHint.PressAsync("Escape");
        await Expect(tip).ToHaveCountAsync(0);
        await Expect(edgeHint).ToBeFocusedAsync();

        var edgePopover = example.GetByRole(AriaRole.Button, new() { Name = "Edge popover", Exact = true });
        await edgePopover.ClickAsync();
        var details = example.GetByRole(AriaRole.Region, new() { Name = "Edge details", Exact = true });
        await Expect(details).ToHaveCSSAsync("color-scheme", "dark");
        await page.SetViewportSizeAsync(520, 680);
        var scroller = example.GetByRole(AriaRole.Region, new() { Name = "Overlay scroller" });
        await scroller.EvaluateAsync("element => element.scrollBy(0, -12)");
        await AssertOnScreenAsync(page, details);
        await edgePopover.PressAsync("Escape");
        await Expect(details).ToHaveCountAsync(0);
        await Expect(edgePopover).ToBeFocusedAsync();
        await edgeHint.ScrollIntoViewIfNeededAsync();
        await edgeHint.FocusAsync();
        await Expect(tip).ToBeVisibleAsync();
        await AssertOnScreenAsync(page, tip);
        await edgeHint.PressAsync("Escape");
        await Expect(tip).ToHaveCountAsync(0);

        var target = example.GetByRole(AriaRole.Group, new() { Name = "Report context actions", Exact = true });
        await target.PressAsync("Shift+F10");
        var contextMenu = example.GetByRole(AriaRole.Menu, new() { Name = "Report context menu" });
        var preview = contextMenu.GetByRole(AriaRole.Menuitem, new() { Name = "Preview report" });
        var review = contextMenu.GetByRole(AriaRole.Menuitem, new() { Name = "Mark for review" });
        await Expect(preview).ToBeFocusedAsync();
        await preview.PressAsync("ArrowDown");
        await Expect(review).ToBeFocusedAsync();
        await review.PressAsync("Enter");
        await Expect(contextMenu).ToHaveCountAsync(0);
        await Expect(example.GetByRole(AriaRole.Status)).ToHaveTextAsync("Report marked for review.");
        await Expect(target).ToBeFocusedAsync();
        await target.ClickAsync(new() { Button = MouseButton.Right });
        await Expect(preview).ToBeFocusedAsync();
        await preview.PressAsync("Escape");
        await Expect(target).ToBeFocusedAsync();

        var dialogTrigger = example.GetByRole(AriaRole.Button, new() { Name = "Open report dialog" });
        await dialogTrigger.PressAsync("Enter");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Report dialog" });
        var options = dialog.GetByRole(AriaRole.Button, new() { Name = "Report options", Exact = true });
        await Expect(options).ToBeFocusedAsync();
        await options.ClickAsync();
        var actions = dialog.GetByRole(AriaRole.Button, new() { Name = "Report actions", Exact = true });
        await actions.PressAsync("ArrowDown");
        var menu = dialog.GetByRole(AriaRole.Menu, new() { Name = "Report actions", Exact = true });
        var command = menu.GetByRole(AriaRole.Menuitem, new() { Name = "Preview report", Exact = true });
        await Expect(command).ToBeFocusedAsync();
        Assert.NotEqual(await StyleAsync(dialog, "box-shadow"), await StyleAsync(menu, "box-shadow"));
        await command.PressAsync("Escape");
        await Expect(menu).ToHaveCountAsync(0);
        await Expect(actions).ToBeFocusedAsync();
        await actions.ClickAsync();
        await command.ClickAsync(new() { Timeout = 3_000 });
        await Expect(actions).ToBeFocusedAsync();
        await actions.PressAsync("Escape");
        await Expect(options).ToBeFocusedAsync();
        await options.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(dialogTrigger).ToBeFocusedAsync();
        await Expect(example.GetByRole(AriaRole.Status)).ToHaveTextAsync("Report previewed.");

        await AssertStylePolicyAsync(page);
    }

    internal static async Task OpenWithStylePolicyAsync(IPage page, string url, bool applyStylePolicy)
    {
        await page.AddInitScriptAsync("""
            window.commandCspViolations = [];
            document.addEventListener('securitypolicyviolation', event =>
                window.commandCspViolations.push(event.violatedDirective));
            """);
        if (applyStylePolicy)
        {
            await page.RouteAsync(url, async route =>
            {
                var response = await route.FetchAsync();
                var headers = new Dictionary<string, string>(response.Headers)
                {
                    ["content-security-policy"] = "style-src 'self'",
                };
                await route.FulfillAsync(new() { Response = response, Headers = headers });
            });
        }

        var navigation = await page.GotoAsync(url);
        Assert.NotNull(navigation);
        // WebKit's navigation header map can retain only the last of the server's CSP headers.
        var policies = applyStylePolicy
            ? await navigation.HeaderValuesAsync("content-security-policy")
            : (await page.APIRequest.GetAsync(url)).HeadersArray
                .Where(header => header.Name.Equals("content-security-policy", StringComparison.OrdinalIgnoreCase))
                .Select(header => header.Value)
                .ToArray();
        Assert.Contains(policies, policy => policy.Contains("style-src 'self'", StringComparison.Ordinal));
    }

    internal static async Task AssertStylePolicyAsync(IPage page) =>
        Assert.Empty(await page.EvaluateAsync<string[]>("window.commandCspViolations"));

    internal static async Task AssertAccessibleAsync(ILocator locator)
    {
        var result = await locator.RunAxe();
        var violations = result.Violations
            .Where(violation => violation.Impact is "critical" or "serious")
            .Select(violation => $"{violation.Id}: {string.Join(", ", violation.Nodes.Select(node => node.Target))}")
            .ToArray();
        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    internal static Task<string> StyleAsync(ILocator locator, string property) =>
        locator.EvaluateAsync<string>("(element, property) => getComputedStyle(element).getPropertyValue(property)", property);

    internal static async Task AssertOnScreenAsync(IPage page, ILocator locator)
    {
        var size = page.ViewportSize!;
        var box = await locator.BoundingBoxAsync();
        Assert.NotNull(box);
        Assert.InRange(box.X, 0, size.Width - box.Width);
        Assert.InRange(box.Y, 0, size.Height - box.Height);
    }
}
