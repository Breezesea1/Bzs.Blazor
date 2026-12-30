using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using Microsoft.VisualBasic.FileIO;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GridFlowBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task PointerAndKeyboardReorderRetainFocusAndRespectFrozenColumns()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Stock records");
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Use provider" }).CheckAsync();
        await Expect(table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 1" })).ToBeVisibleAsync();
        var stockSection = Page.GetByRole(AriaRole.Region, new() { Name = "Grid workflows" });
        var requests = stockSection.GetByText("Provider requests:", new() { Exact = false });
        await Expect(requests).ToHaveTextAsync("Provider requests: 1");

        var item = table.GetByRole(AriaRole.Button, new() { Name = "Move Item column" });
        await item.PressAsync("ArrowLeft");
        await AssertOrder(table, "ID", "Item", "Amount", "Note");
        await item.PressAsync("ArrowRight");
        await AssertOrder(table, "ID", "Amount", "Item", "Note");
        await Expect(item).ToBeFocusedAsync();

        await DragAsync(item, Column(table, "Amount"));
        await AssertOrder(table, "ID", "Item", "Amount", "Note");
        await Expect(item).ToBeFocusedAsync();
        await DragAsync(item, Column(table, "Amount"), cancel: true);
        await AssertOrder(table, "ID", "Item", "Amount", "Note");

        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Decline changes" }).CheckAsync();
        await item.PressAsync("ArrowRight");
        await AssertOrder(table, "ID", "Item", "Amount", "Note");
        await Expect(item).ToBeFocusedAsync();
        await Expect(requests).ToHaveTextAsync("Provider requests: 1");
        AssertNoUnexpectedBrowserErrors("Column reorder");
    }

    [Fact]
    public async Task RangeSelectionExtendsAcrossPagesByKeyboardAndReloadedKeys()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Stock records");
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Use provider" }).CheckAsync();
        var start = table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 2", Exact = true });
        await start.ClickAsync();
        await Expect(start).ToBeCheckedAsync();
        var section = Page.GetByRole(AriaRole.Region, new() { Name = "Grid workflows" });
        await section.GetByRole(AriaRole.Button, new() { Name = "Next page" }).ClickAsync();
        var end = table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 5", Exact = true });
        await end.PressAsync("Shift+Space");
        await Expect(end).ToBeCheckedAsync();
        await Expect(section.GetByText("4 selected", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 4", Exact = true })).ToBeCheckedAsync();

        await section.GetByRole(AriaRole.Button, new() { Name = "Previous page" }).ClickAsync();
        await Expect(start).ToBeCheckedAsync();
        AssertNoUnexpectedBrowserErrors("Range selection");
    }

    [Fact]
    public async Task VirtualRowsFollowScrollResizeAndAcceptedQuery()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Virtual stock");
        var viewport = Page.GetByRole(AriaRole.Region, new() { Name = "Scrollable rows" });
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Lantern 00001" })).ToBeVisibleAsync();
        Assert.InRange(await table.Locator("tbody tr[aria-rowindex]").CountAsync(), 6, 15);
        await viewport.EvaluateAsync("el => el.scrollTop = 220000");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Canvas 05000" })).ToBeVisibleAsync();
        Assert.InRange(await table.Locator("tbody tr[aria-rowindex]").CountAsync(), 6, 15);

        var id = table.GetByRole(AriaRole.Cell, new() { Name = "5000", Exact = true });
        await id.PressAsync("ArrowRight");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Canvas 05000" })).ToBeFocusedAsync();

        var lastLoadedId = table.Locator("tbody tr[aria-rowindex]").Last.GetByRole(AriaRole.Cell).Nth(1);
        var nextId = int.Parse(await lastLoadedId.InnerTextAsync(), System.Globalization.CultureInfo.InvariantCulture) + 1;
        await lastLoadedId.EvaluateAsync("cell => cell.focus({ preventScroll: true })");
        await Page.Keyboard.PressAsync("ArrowDown");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = nextId.ToString(), Exact = true })).ToBeFocusedAsync();

        var section = Page.GetByRole(AriaRole.Region, new() { Name = "Virtual scrolling" });
        var windowHeight = await viewport.EvaluateAsync<int>("el => el.clientHeight");
        await section.GetByRole(AriaRole.Button, new() { Name = "Resize viewport" }).ClickAsync();
        await Expect(viewport).ToHaveCSSAsync("max-block-size", "160px");
        Assert.True(await viewport.EvaluateAsync<int>("el => el.clientHeight") < windowHeight);
        await viewport.ScrollIntoViewIfNeededAsync();
        await viewport.EvaluateAsync("el => el.scrollTop = el.scrollHeight");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Lantern 10003" })).ToBeInViewportAsync();

        await section.GetByRole(AriaRole.Button, new() { Name = "ID", Exact = true }).ClickAsync();
        await section.GetByRole(AriaRole.Button, new() { Name = "ID", Exact = true }).ClickAsync();
        var search = section.GetByRole(AriaRole.Searchbox);
        await search.FillAsync("Canvas");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Canvas 10002" })).ToBeInViewportAsync();
        await search.FillAsync("Missing");
        await Expect(table.GetByText("No data", new() { Exact = true })).ToBeVisibleAsync();
        await search.FillAsync("");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Lantern 10003" })).ToBeInViewportAsync();

        await Page.SetViewportSizeAsync(320, 820);
        Assert.True(await viewport.EvaluateAsync<bool>("""
            el => {
                const bounds = el.getBoundingClientRect();
                return bounds.left >= 0 && bounds.right <= innerWidth && el.scrollWidth > el.clientWidth;
            }
            """), "At phone width the rows must scroll inside a viewport that fits the page.");
        AssertNoUnexpectedBrowserErrors("Virtual scroll");
    }

    [Fact]
    public async Task ProviderWindowFailureLeavesVisibleRowsAndRetryRestoresTheRequestedLocation()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Virtual stock");
        var region = Page.GetByRole(AriaRole.Region, new() { Name = "Virtual scrolling" });
        var viewport = region.GetByRole(AriaRole.Region, new() { Name = "Scrollable rows" });
        await region.GetByRole(AriaRole.Checkbox, new() { Name = "Load provider windows" }).CheckAsync();
        // The previous local result has the same first row and is also idle.
        // Wait for the provider-only action, then for its first accepted window.
        var failWindow = region.GetByRole(AriaRole.Button, new() { Name = "Fail next window" });
        await Expect(failWindow).ToBeEnabledAsync();
        await Expect(table).ToHaveAttributeAsync("aria-rowcount", "10004");
        var first = table.GetByRole(AriaRole.Cell, new() { Name = "Lantern 00001" });
        await Expect(first).ToBeVisibleAsync();
        await Expect(table).ToHaveAttributeAsync("aria-busy", "false");
        await failWindow.ClickAsync();
        await viewport.EvaluateAsync("el => el.scrollTop = 220000");
        var error = region.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Data could not be loaded" });
        await Expect(error).ToBeVisibleAsync();
        await Expect(first).ToBeInViewportAsync();
        await error.GetByRole(AriaRole.Button, new() { Name = "Retry" }).ClickAsync();
        await Expect(error).ToHaveCountAsync(0);
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Canvas 05000" })).ToBeInViewportAsync();
        await viewport.ScrollIntoViewIfNeededAsync();
        await viewport.EvaluateAsync("el => el.scrollTop = el.scrollHeight");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Lantern 10003" })).ToBeInViewportAsync();
        await failWindow.ClickAsync();
        await viewport.EvaluateAsync("el => el.scrollTop = 88000");
        await Expect(error).ToBeVisibleAsync();
        await viewport.EvaluateAsync("el => el.scrollTop = 132000");
        await Expect(error).ToHaveCountAsync(0);
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Canvas 03000" })).ToBeInViewportAsync();
        AssertNoUnexpectedBrowserErrors("Provider windows");
    }

    [Fact]
    public async Task CellNavigationAndClipboardExposeTheDisplayedTypedValueAndDenial()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Stock records");
        var header = Column(table, "Amount");
        var amount = table.GetByRole(AriaRole.Cell, new() { Name = "1,234.50", Exact = true });
        await header.PressAsync("ArrowDown");
        await Expect(amount).ToBeFocusedAsync();
        await amount.PressAsync("Home");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "1", Exact = true })).ToBeFocusedAsync();
        await amount.PressAsync("ArrowUp");
        await Expect(header).ToBeFocusedAsync();
        await header.PressAsync("ArrowUp");
        await Expect(header).ToBeFocusedAsync();

        if (BrowserName == "chromium")
        {
            var cdp = await Context.NewCDPSessionAsync(Page);
            var origin = new Uri(Page.Url).GetLeftPart(UriPartial.Authority);
            await cdp.SendAsync("Browser.setPermission", new Dictionary<string, object>
            {
                ["permission"] = new { name = "clipboard-write" },
                ["setting"] = "denied",
                ["origin"] = origin,
            });

            await amount.PressAsync("Control+c");
            var section = Page.GetByRole(AriaRole.Region, new() { Name = "Grid workflows" });
            var error = section.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Could not copy the cell" });
            await Expect(error).ToBeVisibleAsync();
            await Expect(section.GetByText("Cell copied.", new() { Exact = true })).ToHaveCountAsync(0);
            await Expect(amount).ToBeFocusedAsync();

            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
            await amount.PressAsync("Control+c");
            await Expect(section.GetByText("Cell copied.", new() { Exact = true })).ToBeVisibleAsync();
            Assert.Equal("1,234.50", await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));
            await amount.EvaluateAsync("""
                cell => {
                    const selection = document.getSelection();
                    const range = document.createRange();
                    range.setStart(cell.firstChild, 0);
                    range.setEnd(cell.firstChild, 1);
                    selection.removeAllRanges();
                    selection.addRange(range);
                }
                """);
            await Page.Keyboard.PressAsync("Control+c");
            Assert.Equal("1", await Page.EvaluateAsync<string>("() => document.getSelection().toString()"));
        }

        var editor = table.GetByRole(AriaRole.Textbox, new() { Name = "Note for record 1" });
        await editor.PressAsync("ArrowLeft");
        await Expect(editor).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("Cell keyboard navigation");
    }

    [Fact]
    public async Task DensityAndMaterialKeepTheCellEditorLegibleAndFocused()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Stock records");
        var section = Page.GetByRole(AriaRole.Region, new() { Name = "Grid workflows" });
        var heading = Column(table, "Amount");
        var amount = table.GetByRole(AriaRole.Cell, new() { Name = "1,234.50", Exact = true });
        var editor = table.GetByRole(AriaRole.Textbox, new() { Name = "Note for record 1" });
        var checkbox = table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 1", Exact = true });
        await checkbox.ClickAsync();
        await Expect(checkbox).ToBeCheckedAsync();
        var compact = await amount.BoundingBoxAsync();
        await section.GetByRole(AriaRole.Button, new() { Name = "Toggle density" }).ClickAsync();
        var comfortable = await amount.BoundingBoxAsync();
        Assert.NotNull(compact);
        Assert.NotNull(comfortable);
        Assert.True(comfortable.Height > compact.Height);
        var header = await heading.BoundingBoxAsync();
        Assert.NotNull(header);
        Assert.InRange(Math.Abs(header.X - comfortable.X), 0, 1);
        Assert.InRange(Math.Abs(header.Width - comfortable.Width), 0, 1);

        await editor.FillAsync("");
        await table.GetByRole(AriaRole.Button, new() { Name = "Validate note" }).ClickAsync();
        await Expect(table.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Enter a note." })).ToBeVisibleAsync();
        await editor.FillAsync("Retained draft");
        var scope = section.Locator("[data-bzs-theme]");
        var toolbar = section.Locator("[data-bzs-glass-layer='elevated']");
        await Expect(scope).ToHaveAttributeAsync("data-bzs-theme", "light");
        var lightFill = await table.EvaluateAsync<string>("el => getComputedStyle(el).backgroundColor");
        var glassFilter = await toolbar.EvaluateAsync<string>("el => getComputedStyle(el).backdropFilter");
        Assert.StartsWith("blur(", glassFilter, StringComparison.Ordinal);
        await editor.PressAsync("Alt+t");
        await Expect(scope).ToHaveAttributeAsync("data-bzs-theme", "dark");
        await Expect(editor).ToBeFocusedAsync();
        await Expect(editor).ToHaveValueAsync("Retained draft");
        await Expect(checkbox).ToBeCheckedAsync();
        await Expect(table.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Enter a note." })).ToBeVisibleAsync();
        var darkFill = await table.EvaluateAsync<string>("el => getComputedStyle(el).backgroundColor");
        Assert.NotEqual(lightFill, darkFill);
        await section.GetByRole(AriaRole.Button, new() { Name = "Toggle toolbar material" }).ClickAsync();
        await Expect(toolbar).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(editor).ToHaveValueAsync("Retained draft");
        await Expect(checkbox).ToBeCheckedAsync();
        Assert.Equal(darkFill, await table.EvaluateAsync<string>("el => getComputedStyle(el).backgroundColor"));
        AssertNoUnexpectedBrowserErrors("Grid appearance");
    }

    [Fact]
    public async Task CsvDownloadContainsTheAdvertisedScopeAndAProviderFailureCanBeRetried()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Stock records");
        var section = Page.GetByRole(AriaRole.Region, new() { Name = "Grid workflows" });
        var scope = section.GetByLabel("CSV rows");
        var downloadButton = section.GetByRole(AriaRole.Button, new() { Name = "Download CSV" });
        await Expect(section.GetByText("Visible columns in export order: ID, Item, Amount, Note")).ToBeVisibleAsync();
        await scope.SelectOptionAsync("FullQuery");
        var local = await DownloadAsync(downloadButton);
        Assert.Equal(["ID", "Item", "Amount", "Note"], local[0]);
        Assert.Equal("temperature, \"check\"\n夜班", local[2][3]);
        Assert.Equal("", local[3][3]);
        Assert.Equal("'=1+1", local[6][3]);

        await section.GetByRole(AriaRole.Checkbox, new() { Name = "Use provider" }).CheckAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Harbor sensor" })).ToBeVisibleAsync();
        await section.GetByRole(AriaRole.Button, new() { Name = "Fail next export" }).ClickAsync();
        var downloads = 0;
        Page.Download += (_, _) => downloads++;
        await downloadButton.ClickAsync();
        await Expect(section.GetByText("CSV export failed. Try again.")).ToBeVisibleAsync();
        Assert.Equal(0, downloads);
        Assert.Equal(local.Select(row => string.Join("|", row)),
            (await DownloadAsync(downloadButton)).Select(row => string.Join("|", row)));
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Harbor sensor" })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("CSV");
    }

    [Fact]
    public async Task GroupedFilterAndSavedViewKeepIndependentAcceptedState()
    {
        BeginBrowserGateTest();
        var table = await OpenAsync("Stock records");
        var section = Page.GetByRole(AriaRole.Region, new() { Name = "Grid workflows" });
        await section.GetByRole(AriaRole.Checkbox, new() { Name = "Use provider" }).CheckAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Harbor sensor" })).ToBeVisibleAsync();
        await section.GetByRole(AriaRole.Button, new() { Name = "Apply grouped filter" }).ClickAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Bracket" })).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Sealed case" })).ToHaveCountAsync(0);

        await section.GetByText("Save or restore a view", new() { Exact = true }).ClickAsync();
        await section.GetByRole(AriaRole.Button, new() { Name = "Save query", Exact = true }).ClickAsync();
        var query = section.GetByLabel("Query JSON");
        await Expect(query).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("filterGroup"));
        await section.GetByRole(AriaRole.Button, new() { Name = "Save layout", Exact = true }).ClickAsync();
        var layout = section.GetByLabel("Layout JSON");
        await Expect(layout).ToHaveValueAsync(new System.Text.RegularExpressions.Regex("columnKey"));

        await table.GetByRole(AriaRole.Button, new() { Name = "Move Item column" }).PressAsync("ArrowRight");
        await AssertOrder(table, "ID", "Amount", "Item", "Note");
        await section.GetByRole(AriaRole.Button, new() { Name = "Clear all", Exact = true }).ClickAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Sealed case" })).ToBeVisibleAsync();
        await section.GetByRole(AriaRole.Button, new() { Name = "Restore query", Exact = true }).ClickAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Bracket" })).ToBeVisibleAsync();
        await AssertOrder(table, "ID", "Amount", "Item", "Note");

        await section.GetByRole(AriaRole.Button, new() { Name = "Restore layout", Exact = true }).ClickAsync();
        await AssertOrder(table, "ID", "Item", "Amount", "Note");
        await Expect(section.GetByText("Provider requests: 4", new() { Exact = true })).ToBeVisibleAsync();
        await layout.FillAsync("{\"version\":99,\"layout\":{}}");
        await section.GetByRole(AriaRole.Button, new() { Name = "Restore layout", Exact = true }).ClickAsync();
        await Expect(section.GetByRole(AriaRole.Alert).Filter(new() { HasText = "This view could not be restored." })).ToBeVisibleAsync();
        await AssertOrder(table, "ID", "Item", "Amount", "Note");
        AssertNoUnexpectedBrowserErrors("Saved views");
    }

    [Theory]
    [InlineData("webassembly")]
    [InlineData("auto")]
    public async Task InteractiveRenderModesReachAndNavigateDistantRows(string mode)
    {
        BeginBrowserGateTest(mode);
        var table = await OpenAsync("Virtual stock", mode);
        var viewport = Page.GetByRole(AriaRole.Region, new() { Name = "Scrollable rows" });
        await viewport.EvaluateAsync("el => el.scrollTop = 220000");
        var id = table.GetByRole(AriaRole.Cell, new() { Name = "5000", Exact = true });
        await id.PressAsync("ArrowRight");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Canvas 05000" })).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors($"Grid workflows in {mode}");
    }

    [Fact]
    public async Task GridWorkflowsHaveNoSeriousAccessibilityViolations()
    {
        BeginBrowserGateTest();
        await OpenAsync("Stock records");
        var result = await Page.RunAxe();
        var violations = result.Violations
            .Where(violation => violation.Impact is "critical" or "serious")
            .Select(violation => $"{violation.Id}: {string.Join(", ", violation.Nodes.Select(node => node.Target))}")
            .ToArray();
        Assert.True(violations.Length == 0, string.Join(Environment.NewLine, violations));
    }

    private async Task<ILocator> OpenAsync(string tableName, string renderMode = "server")
    {
        await Page.SetViewportSizeAsync(1440, 1000);
        var address = server.Urls.ProductivityRenderMode(renderMode, DemoDestinationUrls.English);
        var response = await Page.GotoAsync(address + (address.Contains('?') ? "&" : "?") + "gridWorkflows=true");
        Assert.True(response?.Ok ?? false);
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");
        var table = Page.GetByRole(AriaRole.Table, new() { Name = tableName, Exact = true });
        await Expect(table).ToHaveAttributeAsync("data-bzs-grid-keyboard-ready", "true");
        return table;
    }

    private static ILocator Column(ILocator table, string title) =>
        table.GetByRole(AriaRole.Columnheader, new() { NameRegex = new($"^{title}( |$)") });

    private async Task DragAsync(ILocator source, ILocator target, bool cancel = false)
    {
        await source.ScrollIntoViewIfNeededAsync();
        var from = await source.BoundingBoxAsync();
        var to = await target.BoundingBoxAsync();
        Assert.NotNull(from);
        Assert.NotNull(to);
        await Page.Mouse.MoveAsync(from.X + from.Width / 2, from.Y + from.Height / 2);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(to.X + to.Width / 2, to.Y + to.Height / 2, new() { Steps = 5 });
        if (cancel)
        {
            await Page.Keyboard.PressAsync("Escape");
        }
        await Page.Mouse.UpAsync();
    }

    private async Task AssertOrder(ILocator table, params string[] titles)
    {
        var headers = table.GetByRole(AriaRole.Columnheader);
        for (var index = 0; index < titles.Length; index++)
        {
            await Expect(headers.Nth(index + 1)).ToContainTextAsync(titles[index]);
        }
    }

    private async Task<List<string[]>> DownloadAsync(ILocator trigger)
    {
        var download = await Page.RunAndWaitForDownloadAsync(() => trigger.ClickAsync());
        Assert.Equal("grid.csv", download.SuggestedFilename);
        await using var stream = await download.CreateReadStreamAsync();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        buffer.Position = 0;
        using var parser = new TextFieldParser(buffer);
        parser.Delimiters = [","];
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;
        var rows = new List<string[]>();
        while (!parser.EndOfData)
        {
            rows.Add(parser.ReadFields()!);
        }
        return rows;
    }
}
