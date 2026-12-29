using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureTreeBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task TreeFollowsVisibleHierarchyAndRetainsTheCurrentPathAfterRefresh()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("tabs-runtime-status")).ToHaveTextAsync("Interactive runtime ready");
        var demo = Page.GetByRole(AriaRole.Region, new() { Name = "Field guides" });
        var tree = demo.GetByRole(AriaRole.Tree, new() { Name = "Guide sections" });
        var overview = tree.GetByRole(AriaRole.Treeitem, new() { Name = "Overview", Exact = true });
        var distribution = tree.GetByRole(AriaRole.Treeitem, new() { Name = "Distribution", Exact = true });
        var districts = tree.GetByRole(AriaRole.Treeitem, new() { Name = "District routes", Exact = true });
        var east = tree.GetByRole(AriaRole.Treeitem, new() { Name = "East district", Exact = true });

        await overview.FocusAsync();
        await overview.PressAsync("ArrowDown");
        await Expect(distribution).ToBeFocusedAsync();
        await distribution.PressAsync("ArrowRight");
        await Expect(distribution).ToHaveAttributeAsync("aria-expanded", "true");
        await distribution.PressAsync("ArrowRight");
        await Expect(districts).ToBeFocusedAsync();
        await districts.PressAsync("ArrowRight");
        await Expect(districts).ToHaveAttributeAsync("aria-expanded", "true");
        await districts.PressAsync("ArrowRight");
        await Expect(east).ToBeFocusedAsync();
        await east.PressAsync("End");
        await Expect(east).ToBeFocusedAsync();
        await east.PressAsync("Enter");
        await Expect(east).ToHaveAttributeAsync("aria-current", "page");
        await east.PressAsync("ArrowLeft");
        await Expect(districts).ToBeFocusedAsync();
        await districts.PressAsync("ArrowLeft");
        await Expect(districts).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(districts).ToBeFocusedAsync();
        await Expect(east).ToHaveCountAsync(0);

        await demo.GetByRole(AriaRole.Button, new() { Name = "Refresh guides" }).ClickAsync();
        await districts.ClickAsync();
        var updated = tree.GetByRole(AriaRole.Treeitem, new() { Name = "East district (updated)", Exact = true });
        await Expect(updated).ToHaveAttributeAsync("aria-current", "page");
        await Expect(tree.GetByRole(AriaRole.Treeitem, new() { Name = "West district draft" })).ToBeDisabledAsync();
        await overview.ClickAsync();
        await Expect(overview).ToHaveAttributeAsync("aria-current", "page");
        await Expect(demo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Guide overview");
    }
}
