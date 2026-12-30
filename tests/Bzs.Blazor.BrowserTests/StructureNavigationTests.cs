using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureNavigationTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData("ltr", "ArrowRight")]
    [InlineData("rtl", "ArrowLeft")]
    public async Task PaginationMovesFocusIndependentlyAndSkipsUnavailableCommands(string direction, string forward)
    {
        BeginBrowserGateTest(direction);
        await Page.SetViewportSizeAsync(640, 800);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("tabs-runtime-status")).ToHaveTextAsync("Interactive runtime ready");
        var pagination = Page.GetByRole(AriaRole.Navigation, new() { Name = "Archive pages" });
        await pagination.EvaluateAsync("(element, direction) => { element.dir = direction; element.style.zoom = '2'; }", direction);
        await Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });

        var first = pagination.GetByRole(AriaRole.Button).Filter(new() { HasTextRegex = new("^1$") });
        var second = pagination.GetByRole(AriaRole.Button).Filter(new() { HasTextRegex = new("^2$") });
        var third = pagination.GetByRole(AriaRole.Button).Filter(new() { HasTextRegex = new("^3$") });
        await first.FocusAsync();
        await first.PressAsync(forward);
        await Expect(second).ToBeFocusedAsync();
        await Expect(first).ToHaveAttributeAsync("aria-current", "page");
        await second.PressAsync(forward);
        await Expect(third).ToBeFocusedAsync();
        await third.PressAsync("Enter");
        await Expect(Page.GetByText("Page 3 requires approval.")).ToBeVisibleAsync();
        await Expect(first).ToHaveAttributeAsync("aria-current", "page");
        await third.PressAsync("Home");
        await Expect(first).ToBeFocusedAsync();
        await Expect(pagination.GetByRole(AriaRole.Button, new() { Name = "Go to first page" })).ToBeDisabledAsync();
    }

    [Fact]
    public async Task CurrentRouteAndDeclinedTabRemainIdentifiableAtEnlargedScale()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(640, 800);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));
        var navigation = Page.GetByRole(AriaRole.Navigation, new() { Name = "Archive destinations" });
        await Expect(navigation.GetByRole(AriaRole.Link, new() { Name = "Documentation and collaborative project history" }))
            .ToHaveAttributeAsync("aria-current", "page");

        var records = navigation.GetByRole(AriaRole.Link, new() { Name = "Approved records for the international operations review" });
        await records.ClickAsync();
        await Expect(Page.GetByTestId("tabs-runtime-status")).ToHaveTextAsync("Interactive runtime ready");
        await Expect(records).ToHaveAttributeAsync("aria-current", "page");
        await Expect(navigation.Locator("[aria-current='page']")).ToHaveCountAsync(1);
        var trail = Page.GetByRole(AriaRole.Navigation, new() { Name = "Breadcrumb", Exact = true });
        await trail.EvaluateAsync("element => element.style.zoom = '2'");
        await Expect(trail.Locator("[aria-current='page']")).ToHaveTextAsync("Approved records for the international operations review");
        Assert.True(await trail.EvaluateAsync<bool>("element => element.scrollWidth <= element.clientWidth + 1"));

        var tabs = Page.GetByRole(AriaRole.Tablist, new() { Name = "Archive access" });
        await tabs.EvaluateAsync("element => { element.dir = 'rtl'; element.style.zoom = '2'; }");
        await Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        var published = tabs.GetByRole(AriaRole.Tab, new() { Name = "Published records" });
        var restricted = tabs.GetByRole(AriaRole.Tab, new() { Name = "Restricted records" });
        await published.FocusAsync();
        await published.PressAsync("ArrowLeft");
        await Expect(restricted).ToBeFocusedAsync();
        await restricted.PressAsync("Space");
        await Expect(Page.GetByText("Reviewer access is required.")).ToBeVisibleAsync();
        await Expect(published).ToHaveAttributeAsync("aria-selected", "true");
        await Expect(Page.GetByRole(AriaRole.Navigation, new() { Name = "Archive pages" })).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ServerPrerenderProvidesReadableNavigationAndWorkflowContent()
    {
        BeginBrowserGateTest();
        using var client = new HttpClient();
        var html = await client.GetStringAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        Assert.Contains("aria-label=\"Archive destinations\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-label=\"Guide sections\"", html, StringComparison.Ordinal);
        Assert.Contains("aria-current=\"step\"", html, StringComparison.Ordinal);
        Assert.Contains("Transfer note", html, StringComparison.Ordinal);
    }
}
