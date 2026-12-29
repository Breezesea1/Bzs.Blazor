using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed partial class ReferenceSpecialTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task DataGridSearchKeepsSelectionWhenARowLeavesTheResults()
    {
        var (preview, setting) = await OpenExampleAsync("data-grid", "Data grid", "Show search");
        var search = Named(preview, AriaRole.Searchbox, "Search inventory");
        var lamps = preview.GetByRole(AriaRole.Row).Filter(new() { HasText = "Lamps" });
        var lampSelection = lamps.GetByRole(AriaRole.Checkbox);

        await Expect(search).ToHaveCountAsync(0);
        await lampSelection.PressAsync("Space");
        await Expect(Text(preview, "Selected · 1")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await search.FillAsync("Desks");
        await Expect(Named(preview, AriaRole.Cell, "Desks")).ToBeVisibleAsync();
        await Expect(lamps).ToHaveCountAsync(0);
        await Expect(Text(preview, "Selected · 1")).ToBeVisibleAsync();
        await search.ClearAsync();
        await Expect(lampSelection).ToBeCheckedAsync();
        AssertNoUnexpectedBrowserErrors("data grid reference");
    }

    [Fact]
    public async Task DataGridColumnCanSortInventoryQuantities()
    {
        var (preview, setting) = await OpenExampleAsync("data-grid-column", "Data grid column", "Make quantity sortable");
        var sort = Named(preview, AriaRole.Button, "Quantity");
        var quantities = preview.GetByRole(AriaRole.Cell, new() { NameRegex = new Regex("^(8|24)$") });
        await Expect(sort).ToHaveCountAsync(0);
        await Expect(quantities).ToHaveTextAsync(["24", "8"]);

        await setting.ClickAsync();
        await sort.PressAsync("Enter");
        await Expect(quantities).ToHaveTextAsync(["8", "24"]);
        await sort.PressAsync("Space");
        await Expect(quantities).ToHaveTextAsync(["24", "8"]);
        AssertNoUnexpectedBrowserErrors("data grid column reference");
    }

    private static ILocator Named(ILocator scope, AriaRole role, string name) =>
        scope.GetByRole(role, new() { Name = name, Exact = true });

    private static ILocator Text(ILocator scope, string text) => scope.GetByText(text, new() { Exact = true });

    private async Task<(ILocator Preview, ILocator Setting)> OpenExampleAsync(
        string slug, string title, string setting, bool chinese = false)
    {
        BeginBrowserGateTest(slug);
        var culture = chinese ? "zh-Hans" : DemoDestinationUrls.English;
        var address = new Uri(new Uri(server.Urls.Root()), $"components/{slug}?culture={culture}");
        var response = await Page.GotoAsync(address.AbsoluteUri);
        Assert.True(response?.Ok, $"{address.PathAndQuery} returned {response?.Status}");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(title);
        var preview = Page.GetByRole(AriaRole.Group, new()
        {
            Name = chinese ? "组件预览" : "Component preview",
            Exact = true
        });
        var settings = Page.GetByRole(AriaRole.Group, new()
        {
            Name = chinese ? "示例设置" : "Example settings",
            Exact = true
        });
        var toggle = Named(settings, AriaRole.Button, setting);
        await Expect(toggle).ToBeEnabledAsync();
        return (preview, toggle);
    }
}
