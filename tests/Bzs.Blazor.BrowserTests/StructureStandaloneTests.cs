using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StructureStandaloneTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task PublishedWebAssemblyUnderABasePathLoadsTheStructureComponentsAndTheirBilingualAssets()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.Chinese));
        var tree = Page.GetByRole(AriaRole.Tree, new() { Name = "指南栏目" });
        var branch = tree.GetByRole(AriaRole.Treeitem, new() { Name = "配送", Exact = true });
        await branch.PressAsync("ArrowRight");
        await Expect(branch).ToHaveAttributeAsync("aria-expanded", "true");
        var palette = Page.GetByRole(AriaRole.Dialog, new() { Name = "命令面板" });
        var open = Page.GetByRole(AriaRole.Button, new() { Name = "查找发运命令" });
        await open.ClickAsync();
        var search = palette.GetByRole(AriaRole.Combobox, new() { Name = "搜索命令" });
        await Expect(search).ToBeFocusedAsync();
        await search.FillAsync("导出");
        await search.PressAsync("Enter");
        await Expect(palette).ToHaveCountAsync(0);
        await Expect(open).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("published WebAssembly structure components");
    }
}
