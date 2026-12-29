using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GridAnalysisBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task ExpandedHierarchyAndGroupTotalsHaveNoSeriousAccessibilityViolations()
    {
        BeginBrowserGateTest();
        var section = await OpenAsync(Page);
        var tree = section.GetByRole(AriaRole.Treegrid);
        await Expect(tree).ToHaveAttributeAsync("data-bzs-grid-tree-ready", "true");
        await tree.GetByRole(AriaRole.Button, new() { Name = "Expand Warehouse" }).ClickAsync();
        await tree.GetByRole(AriaRole.Button, new() { Name = "Show details for Shelf" }).ClickAsync();
        await Expect(tree.GetByRole(AriaRole.Button, new() { Name = "Inspect record" })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Tree and group accessibility");
        // Axe inserts its own style probes during analysis. Check the application journey before those probes run.
        var scan = await Page.RunAxe();
        var findings = scan.Violations.Where(violation => violation.Impact is "critical" or "serious")
            .Select(violation => $"{violation.Id}: {string.Join(", ", violation.Nodes.Select(node => node.Target))}")
            .ToArray();
        Assert.True(findings.Length == 0, string.Join(Environment.NewLine, findings));
    }

    [Fact]
    public async Task GroupDisclosuresKeepFocusAndFilteredTotalsMatchAcrossPages()
    {
        BeginBrowserGateTest();
        var section = await OpenAsync(Page);
        var table = section.GetByRole(AriaRole.Table, new() { Name = "Area totals" });
        var north = table.GetByRole(AriaRole.Button, new() { Name = "North (3)", Exact = true });
        await Expect(north).ToBeVisibleAsync();
        var northSummary = table.GetByRole(AriaRole.Rowheader).Filter(new() { Has = Page.GetByRole(AriaRole.Button, new() { Name = "North (3)" }) });
        await Expect(northSummary.GetByText("30", new() { Exact = true })).ToBeVisibleAsync();
        await north.PressAsync("Space");
        await Expect(north).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(north).ToBeFocusedAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Depot" })).ToHaveCountAsync(0);
        await north.ClickAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Depot" })).ToBeVisibleAsync();
        await Expect(north).ToBeFocusedAsync();

        await section.GetByRole(AriaRole.Button, new() { Name = "Go to next page" }).First.ClickAsync();
        await Expect(northSummary.GetByText("30", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Button, new() { Name = "No group value (2)" })).ToBeVisibleAsync();
        var search = section.GetByRole(AriaRole.Searchbox);
        await search.FillAsync("Work");
        await Expect(table.GetByRole(AriaRole.Button, new() { Name = "No group value (1)" })).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Workshop", Exact = true })).ToBeVisibleAsync();
        await Expect(north).ToHaveCountAsync(0);
        await search.FillAsync("Unlisted");
        await Expect(table.GetByText("No data", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Rowheader)).ToHaveCountAsync(0);
        await search.FillAsync("");
        await Expect(north).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Grouping");
    }

    [Fact]
    public async Task TreeDetailsAreUsableAtNarrowWidthAndCollapseRestoresTheVisibleAncestor()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new() { HasTouch = true, ViewportSize = new() { Width = 360, Height = 780 } });
        var section = await OpenAsync(page);
        await page.EvaluateAsync("() => document.documentElement.style.fontSize = '200%'");
        var tree = section.GetByRole(AriaRole.Treegrid, new() { Name = "Location hierarchy" });
        await Expect(tree).ToHaveAttributeAsync("data-bzs-grid-tree-ready", "true");
        var warehouse = TreeRow(page, tree, "Warehouse");
        await warehouse.PressAsync("ArrowRight");
        await Expect(warehouse).ToHaveAttributeAsync("aria-expanded", "true");
        await warehouse.PressAsync("ArrowRight");
        var shelf = TreeRow(page, tree, "Shelf");
        await Expect(shelf).ToBeFocusedAsync();
        await shelf.PressAsync("Enter");
        var bin = TreeRow(page, tree, "Bin");
        await Expect(bin).ToHaveAttributeAsync("aria-level", "3");
        await shelf.PressAsync("ArrowRight");
        await Expect(bin).ToBeFocusedAsync();

        var expandShop = tree.GetByRole(AriaRole.Button, new() { Name = "Expand Shop" });
        await expandShop.TapAsync();
        var counter = TreeRow(page, tree, "Counter");
        await Expect(counter).ToBeVisibleAsync();
        var showBin = bin.GetByRole(AriaRole.Button, new() { Name = "Show details for Bin" });
        // Expanding the last visible row must reveal the action even at 200% text size.
        await showBin.EvaluateAsync("toggle => toggle.scrollIntoView({ block: 'end', inline: 'nearest' })");
        await showBin.ClickAsync();
        var inspect = tree.GetByRole(AriaRole.Button, new() { Name = "Inspect record" });
        await Expect(inspect).ToBeInViewportAsync();
        var hideBin = bin.GetByRole(AriaRole.Button, new() { Name = "Hide details for Bin" });
        await Expect(hideBin).ToBeInViewportAsync();
        await Expect(hideBin).ToBeFocusedAsync();
        await inspect.ClickAsync();
        await Expect(section.GetByText("Inspected: Bin")).ToBeVisibleAsync();
        await inspect.FocusAsync();
        // Retain focus in the detail while the application processes the branch collapse.
        await tree.GetByRole(AriaRole.Button, new() { Name = "Collapse Warehouse" }).EvaluateAsync("button => button.click()");
        await Expect(bin).ToHaveCountAsync(0);
        await Expect(warehouse).ToBeFocusedAsync();
        await Expect(counter).ToBeVisibleAsync();
        await counter.GetByRole(AriaRole.Button, new() { Name = "Show details for Counter" }).ClickAsync();
        await Expect(tree.GetByText("Record 21 · Counter · 11 units")).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Responsive tree grid");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DetailActivationRespectsScrollAndStickyHeader(bool sticky)
    {
        BeginBrowserGateTest(sticky ? "sticky" : "scrolled");
        var page = await NewObservedPageAsync(new() { ViewportSize = new() { Width = 360, Height = 780 } });
        var section = await OpenAsync(page);
        await page.EvaluateAsync("() => document.documentElement.style.fontSize = '200%'");
        var tree = section.GetByRole(AriaRole.Treegrid, new() { Name = "Location hierarchy" });
        await Expect(tree).ToHaveAttributeAsync("data-bzs-grid-tree-ready", "true");
        var toggle = tree.GetByRole(AriaRole.Button, new() { Name = "Show details for Shop" });
        await toggle.EvaluateAsync("""
            (button, sticky) => {
                const table = button.closest('table');
                const observed = new MutationObserver(() => {
                    if (button.getAttribute('aria-expanded') === 'true') {
                        window.detailReady = true;
                        observed.disconnect();
                    }
                });
                observed.observe(table, { attributes: true, attributeFilter: ['data-bzs-grid-tree-ready'] });
                if (sticky) {
                    const grid = table.closest('[data-bzs-sticky-header]');
                    grid.dataset.bzsStickyHeader = 'true';
                    grid.style.setProperty('--bzs-data-grid-max-block-size', '300px');
                    table.parentElement.scrollIntoView({ block: 'center' });
                }
                button.scrollIntoView({ block: sticky ? 'nearest' : 'end', inline: 'nearest' });
                if (!sticky) {
                    // Scroll again between the activation and the controlled update.
                    table.parentElement.addEventListener('click', () => {
                        const scroller = button.closest('main');
                        scroller.scrollBy({ top: 40, behavior: 'instant' });
                        window.userScroll = scroller.scrollTop;
                    }, { once: true });
                }
            }
            """, sticky);
        await toggle.ClickAsync();
        var details = tree.GetByRole(AriaRole.Button, new() { Name = "Inspect record" });
        await Expect(details).ToBeVisibleAsync();
        var hide = tree.GetByRole(AriaRole.Button, new() { Name = "Hide details for Shop" });
        await Expect(hide).ToBeFocusedAsync();
        await page.WaitForFunctionAsync("() => window.detailReady");
        if (!sticky)
        {
            Assert.True(await page.EvaluateAsync<bool>("() => window.userScroll > 0 && Math.abs(document.querySelector('main').scrollTop - window.userScroll) <= 1"));
            return;
        }

        Assert.True(await hide.EvaluateAsync<bool>("""
            button => {
                const box = button.getBoundingClientRect();
                const header = button.closest('table').querySelector('th').getBoundingClientRect();
                const x = box.left + box.width / 2;
                const y = box.top + box.height / 2;
                return box.top >= header.bottom - 1 && button.contains(document.elementFromPoint(x, y));
            }
            """));
    }

    private async Task<ILocator> OpenAsync(IPage page)
    {
        var address = server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English);
        await page.GotoAsync(address + (address.Contains('?') ? "&" : "?") + "gridAnalysis=true");
        await Expect(page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");
        return page.GetByRole(AriaRole.Region, new() { Name = "Grid analysis" });
    }

    private static ILocator TreeRow(IPage page, ILocator tree, string name) => tree.GetByRole(AriaRole.Row)
        .Filter(new() { Has = page.GetByText(name, new() { Exact = true }) });
}
