using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;
using Microsoft.VisualBasic.FileIO;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class AnalysisViewBrowserTests(DemoServerFixture server) : AnalysisViewJourney
{
    [Fact]
    public Task SavedViewRestoresFiltersLayoutAndPageOnServer() => AssertSavedViewAsync(server.Urls);

    [Fact]
    public Task AcceptedAdvancedConditionAgreesWithAllResultsCsv() => AssertAcceptedConditionAndCsvAsync(server.Urls);

    [Fact]
    public async Task UnsupportedViewCanBeRecoveredWithoutAcceptingPartialSettings()
    {
        BeginBrowserGateTest();
        var unsupportedQuery = Uri.EscapeDataString("""{"version":99}""");
        var hiddenNote = Uri.EscapeDataString("""{"version":1,"layout":{"columns":[{"columnKey":"note","visible":false}]}}""");
        var address = server.Urls.To(DemoCatalogDestinations.AnalysisView, DemoDestinationUrls.English,
            query: $"viewQuery={unsupportedQuery}&viewLayout={hiddenNote}");
        var response = await Page.GotoAsync(address);
        Assert.True(response?.Ok);
        var table = Page.GetByRole(AriaRole.Table, new() { Name = "Stock analysis" });
        var alert = Page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "This view could not be restored." });
        await Expect(alert).ToBeVisibleAsync();
        await AssertStockRowsAsync(table, "1", "2");
        await Expect(table.GetByRole(AriaRole.Columnheader).Last).ToContainTextAsync("Note");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Restore saved example" }).ClickAsync();
        await Expect(alert).ToHaveCountAsync(0);
        await AssertStockRowsAsync(table, "3", "7");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save current view" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Status).Filter(new() { HasText = "View saved in the address bar." })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Unsupported analysis view");
    }

    [Fact]
    public async Task HistoryRestoresSavedViewAfterRefiningFromALaterPage()
    {
        BeginBrowserGateTest();
        var table = await OpenAnalysisAsync(server.Urls);
        await Expect(Page.GetByRole(AriaRole.Status, new() { Name = "Advanced condition", Exact = true }))
            .ToContainTextAsync("Inactive.");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Restore saved example" }).ClickAsync();
        await AssertStockRowsAsync(table, "3", "7");
        var originalView = Page.Url;

        var minimumAmount = Page.GetByRole(AriaRole.Spinbutton, new() { Name = "Minimum amount" });
        await minimumAmount.FillAsync("100");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Apply condition" }).ClickAsync();
        await AssertStockRowsAsync(table, "1", "5");
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Previous page" })).ToBeDisabledAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Next page" }).ClickAsync();
        await AssertStockRowsAsync(table, "3", "4");
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Next page" })).ToBeDisabledAsync();

        var saveNavigation = Page.WaitForURLAsync(url => Uri.UnescapeDataString(url) != Uri.UnescapeDataString(originalView));
        await Page.GetByRole(AriaRole.Button, new() { Name = "Save current view" }).ClickAsync();
        await saveNavigation;
        var refinedView = Page.Url;
        await Page.GoBackAsync();
        await Expect(minimumAmount).ToHaveValueAsync("40");
        Assert.Equal(originalView, Page.Url);
        await AssertStockRowsAsync(table, "3", "7");
        await Page.GoForwardAsync();
        await Expect(minimumAmount).ToHaveValueAsync("100");
        Assert.Equal(refinedView, Page.Url);
        await AssertStockRowsAsync(table, "3", "4");

        var reopened = await NewObservedPageAsync(new());
        var response = await reopened.GotoAsync(refinedView);
        Assert.True(response?.Ok);
        await AssertStockRowsAsync(reopened.GetByRole(AriaRole.Table, new() { Name = "Stock analysis" }), "3", "4");
        await Expect(reopened.GetByRole(AriaRole.Status, new() { Name = "Advanced condition", Exact = true }))
            .ToContainTextAsync("amount exceeds 100");
        AssertNoUnexpectedBrowserErrors("Analysis view history");
    }

    [Fact]
    public async Task CrossPageSelectionLeavesBothCsvScopesExplicitAndInLayoutOrder()
    {
        BeginBrowserGateTest();
        var table = await OpenAnalysisAsync(server.Urls);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Restore saved example" }).ClickAsync();
        await AssertStockRowsAsync(table, "3", "7");

        var previous = Page.GetByRole(AriaRole.Button, new() { Name = "Previous page" });
        var next = Page.GetByRole(AriaRole.Button, new() { Name = "Next page" });
        await previous.ClickAsync();
        var anchor = table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 5", Exact = true });
        await anchor.PressAsync("Space");
        await Expect(anchor).ToBeCheckedAsync();
        await next.ClickAsync();
        var target = table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 7", Exact = true });
        await target.PressAsync("Shift+Space");
        await Expect(target).ToBeCheckedAsync();
        await Expect(table.GetByRole(AriaRole.Checkbox, new() { Name = "Record 3", Exact = true })).ToBeCheckedAsync();
        await Expect(Page.GetByRole(AriaRole.Status, new() { Name = "Accepted selection" })).ToHaveTextAsync("IDs 3, 5, 7");
        await Expect(Page.GetByText("Selected records do not limit either CSV scope.", new() { Exact = true })).ToBeVisibleAsync();

        await Expect(Page.GetByText("Visible columns in export order: ID, Amount, Item", new() { Exact = true })).ToBeVisibleAsync();
        var scope = Page.GetByRole(AriaRole.Combobox, new() { Name = "CSV rows" });
        await scope.SelectOptionAsync(new SelectOptionValue { Label = "All query results" });
        var allRows = await DownloadCsvAsync(Page);
        Assert.Collection(allRows,
            row => Assert.Equal(["ID", "Amount", "Item"], row),
            row => Assert.Equal(["1", "1,234.50", "Harbor sensor"], row),
            row => Assert.Equal(["5", "190.25", "Power supply"], row),
            row => Assert.Equal(["3", "120.00", "Test panel"], row),
            row => Assert.Equal(["7", "56.00", "Mounting kit"], row),
            row => Assert.Equal(["2", "45.00", "Sealed case"], row),
            row => Assert.Equal(["4", "15.50", "Bracket"], row));

        await scope.SelectOptionAsync(new SelectOptionValue { Label = "Current page" });
        Assert.Collection(await DownloadCsvAsync(Page),
            row => Assert.Equal(["ID", "Amount", "Item"], row),
            row => Assert.Equal(["3", "120.00", "Test panel"], row),
            row => Assert.Equal(["7", "56.00", "Mounting kit"], row));
        await previous.ClickAsync();
        await Expect(anchor).ToBeCheckedAsync();
        AssertNoUnexpectedBrowserErrors("Analysis range and CSV");
    }

    [Fact]
    public async Task KeyboardCopyReportsPermissionDenialAndSucceedsOnRetry()
    {
        BeginBrowserGateTest();
        var table = await OpenAnalysisAsync(server.Urls);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Restore saved example" }).ClickAsync();
        await AssertStockRowsAsync(table, "3", "7");

        var header = table.GetByRole(AriaRole.Columnheader, new() { NameRegex = new("^Amount( |$)") });
        var amount = table.GetByRole(AriaRole.Cell, new() { Name = "120.00", Exact = true });
        await header.PressAsync("ArrowDown");
        await Expect(amount).ToBeFocusedAsync();
        await amount.PressAsync("Home");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "3", Exact = true })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("ArrowRight");
        await Expect(amount).ToBeFocusedAsync();

        if (BrowserName == "chromium")
        {
            var origin = new Uri(Page.Url).GetLeftPart(UriPartial.Authority);
            var session = await Context.NewCDPSessionAsync(Page);
            await session.SendAsync("Browser.setPermission", new Dictionary<string, object>
            {
                ["permission"] = new { name = "clipboard-write" },
                ["setting"] = "denied",
                ["origin"] = origin,
            });
            var error = Page.GetByRole(AriaRole.Alert).Filter(new() { HasText = "Could not copy the cell" });
            var success = Page.GetByRole(AriaRole.Status).Filter(new() { HasText = "Cell copied." });
            await Page.Keyboard.PressAsync("ControlOrMeta+c");
            await Expect(error).ToBeVisibleAsync();
            await Expect(success).ToHaveCountAsync(0);
            await Expect(amount).ToBeFocusedAsync();

            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"], new() { Origin = origin });
            await Page.Keyboard.PressAsync("ControlOrMeta+c");
            await Expect(success).ToBeVisibleAsync();
            await Expect(error).ToHaveCountAsync(0);
            Assert.Equal("120.00", await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));
        }

        AssertNoUnexpectedBrowserErrors("Analysis keyboard and clipboard");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StandaloneAnalysisViewBrowserTests(StandaloneWebAssemblyFixture server) : AnalysisViewJourney
{
    [Fact]
    public Task SavedViewRestoresFiltersLayoutAndPageUnderTheBasePath() => AssertSavedViewAsync(server.Urls);

    [Fact]
    public Task AcceptedAdvancedConditionAgreesWithAllResultsCsv() => AssertAcceptedConditionAndCsvAsync(server.Urls);

    [Fact]
    public async Task CatalogLanguageSwitchPreservesTheSavedViewAndUpdatesTheRazor()
    {
        BeginBrowserGateTest();
        var response = await Page.GotoAsync(server.Urls.Root());
        Assert.True(response?.Ok);
        await Page.GetByRole(AriaRole.Navigation, new() { Name = "Bzs.Blazor 目录", Exact = true })
            .GetByRole(AriaRole.Link, new() { Name = "分析视图", Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(server.Urls.To(DemoCatalogDestinations.AnalysisView));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "分析视图", Level = 1 })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "恢复示例视图" }).ClickAsync();
        await AssertStockRowsAsync(Page.GetByRole(AriaRole.Table, new() { Name = "库存分析表" }), "3", "7");
        await Expect(Page.GetByRole(AriaRole.Status, new() { Name = "高级条件", Exact = true }))
            .ToContainTextAsync("金额大于 40");
        var source = Page.GetByRole(AriaRole.Region, new() { Name = "复用 Razor" }).Locator("pre code");
        await Expect(source).ToContainTextAsync("BzsGridViewSerializer.DeserializeQuery");
        await Expect(source).ToContainTextAsync("库存分析表");

        await Page.GetByRole(AriaRole.Radiogroup, new() { Name = "目录语言" }).GetByText("English", new() { Exact = true }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Analysis view", Level = 1 })).ToBeVisibleAsync();
        await AssertStockRowsAsync(Page.GetByRole(AriaRole.Table, new() { Name = "Stock analysis" }), "3", "7");
        Assert.StartsWith(server.Urls.To(DemoCatalogDestinations.AnalysisView) + "?", Page.Url);
        var region = Page.GetByRole(AriaRole.Region, new() { Name = "Reuse the Razor" });
        var englishSource = region.Locator("pre code");
        await Expect(englishSource).ToContainTextAsync("Stock analysis");
        if (BrowserName == "chromium")
        {
            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
            await region.GetByRole(AriaRole.Button, new() { Name = "Copy Razor" }).ClickAsync();
            await Expect(region.GetByRole(AriaRole.Status)).ToHaveTextAsync("Razor copied.");
            var copied = await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()");
            Assert.Equal((await englishSource.TextContentAsync())?.ReplaceLineEndings("\n"), copied.ReplaceLineEndings("\n"));
        }

        AssertNoUnexpectedBrowserErrors("Bilingual analysis view under the standalone base path");
    }
}

public abstract class AnalysisViewJourney : BrowserGatePageTest
{
    protected async Task AssertSavedViewAsync(DemoDestinationUrls urls)
    {
        BeginBrowserGateTest();
        var table = await OpenAnalysisAsync(urls);
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Harbor sensor" })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Restore saved example" }).ClickAsync();

        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Test panel" })).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Mounting kit" })).ToBeVisibleAsync();
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "Harbor sensor" })).ToHaveCountAsync(0);
        await Expect(table.GetByRole(AriaRole.Columnheader)).ToHaveCountAsync(4);
        await Expect(table.GetByRole(AriaRole.Columnheader).Nth(1)).ToContainTextAsync("ID");
        await Expect(table.GetByRole(AriaRole.Columnheader).Nth(2)).ToContainTextAsync("Amount");
        await Expect(table.GetByRole(AriaRole.Columnheader).Nth(3)).ToContainTextAsync("Item");
        await Expect(Page.GetByRole(AriaRole.Spinbutton, new() { Name = "Minimum amount" })).ToHaveValueAsync("40");
        AssertNoUnexpectedBrowserErrors("Saved analysis view");
    }

    protected async Task AssertAcceptedConditionAndCsvAsync(DemoDestinationUrls urls)
    {
        BeginBrowserGateTest();
        await OpenAnalysisAsync(urls);
        var minimumAmount = Page.GetByRole(AriaRole.Spinbutton, new() { Name = "Minimum amount" });
        var status = Page.GetByRole(AriaRole.Status, new() { Name = "Advanced condition", Exact = true });
        const string inactive = "Inactive. Apply the condition to filter by minimum amount and note.";
        const string activeAt40 = "Active. Matches rows where (amount exceeds 40 and the item has a name) or (the note is an empty string).";

        await Expect(minimumAmount).ToHaveValueAsync("40");
        var initial = await DownloadAllResultsAsync(Page);
        Assert.Equal(["1", "2", "3", "4", "5", "6", "7"], initial.Skip(1).Select(row => row[0]));
        Assert.Contains(initial, row => row.SequenceEqual(["6", "Display", "", "'=1+1"]));
        await Expect(status).ToHaveTextAsync(inactive);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Apply condition" }).ClickAsync();
        await Expect(status).ToHaveTextAsync(activeAt40);
        await Expect(Page.GetByText("Showing 1-2 of 6", new() { Exact = true })).ToBeVisibleAsync();
        Assert.Equal(["1", "2", "3", "4", "5", "7"], (await DownloadAllResultsAsync(Page)).Skip(1).Select(row => row[0]));

        await minimumAmount.FillAsync("100");
        await minimumAmount.PressAsync("Tab");
        await Expect(minimumAmount).ToHaveValueAsync("100");
        await Expect(status).ToHaveTextAsync(activeAt40);
        Assert.Equal(["1", "2", "3", "4", "5", "7"], (await DownloadAllResultsAsync(Page)).Skip(1).Select(row => row[0]));
        await SaveViewAsync();
        var reopened = await NewObservedPageAsync(new());
        Assert.True((await reopened.GotoAsync(Page.Url))?.Ok);
        await Expect(reopened.GetByRole(AriaRole.Status, new() { Name = "Advanced condition", Exact = true })).ToHaveTextAsync(activeAt40);
        Assert.Equal(["1", "2", "3", "4", "5", "7"], (await DownloadAllResultsAsync(reopened)).Skip(1).Select(row => row[0]));

        await Page.GetByRole(AriaRole.Button, new() { Name = "Restore saved example" }).ClickAsync();
        await AssertStockRowsAsync(Page.GetByRole(AriaRole.Table, new() { Name = "Stock analysis" }), "3", "7");
        await Expect(status).ToHaveTextAsync(activeAt40);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Clear all", Exact = true }).ClickAsync();
        await Expect(status).ToHaveTextAsync(inactive);
        await Expect(Page.GetByText("Showing 1-2 of 7", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(minimumAmount).ToHaveValueAsync("40");
        Assert.Equal(["1", "5", "3", "7", "2", "4", "6"], (await DownloadAllResultsAsync(Page)).Skip(1).Select(row => row[0]));

        await SaveViewAsync();
        // Open each saved URL independently. Replacing the first document here
        // can abort its Interactive Auto downloads before the browser finishes.
        var cleared = await NewObservedPageAsync(new());
        Assert.True((await cleared.GotoAsync(Page.Url))?.Ok);
        await Expect(cleared.GetByRole(AriaRole.Status, new() { Name = "Advanced condition", Exact = true })).ToHaveTextAsync(inactive);
        Assert.Equal(["1", "5", "3", "7", "2", "4", "6"], (await DownloadAllResultsAsync(cleared)).Skip(1).Select(row => row[0]));
        await Expect(reopened.GetByRole(AriaRole.Status, new() { Name = "Advanced condition", Exact = true })).ToHaveTextAsync(activeAt40);
        AssertNoUnexpectedBrowserErrors("Accepted analysis condition and CSV");

        async Task SaveViewAsync()
        {
            var currentUrl = Page.Url;
            var saved = Page.WaitForURLAsync(url => Uri.UnescapeDataString(url) != Uri.UnescapeDataString(currentUrl));
            await Page.GetByRole(AriaRole.Button, new() { Name = "Save current view" }).ClickAsync();
            await saved;
        }
    }

    private async Task<List<string[]>> DownloadAllResultsAsync(IPage page)
    {
        await Expect(page.GetByRole(AriaRole.Button, new() { Name = "Download CSV" })).ToBeEnabledAsync();
        await page.GetByRole(AriaRole.Combobox, new() { Name = "CSV rows" })
            .SelectOptionAsync(new SelectOptionValue { Label = "All query results" });
        return await DownloadCsvAsync(page);
    }

    protected async Task<ILocator> OpenAnalysisAsync(DemoDestinationUrls urls)
    {
        var response = await Page.GotoAsync(urls.To(DemoCatalogDestinations.AnalysisView, DemoDestinationUrls.English));
        Assert.True(response?.Ok);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Analysis view", Level = 1 })).ToBeVisibleAsync();
        return Page.GetByRole(AriaRole.Table, new() { Name = "Stock analysis" });
    }

    protected static async Task<List<string[]>> DownloadCsvAsync(IPage page)
    {
        var download = await page.RunAndWaitForDownloadAsync(() =>
            page.GetByRole(AriaRole.Button, new() { Name = "Download CSV" }).ClickAsync());
        Assert.Equal("grid.csv", download.SuggestedFilename);
        await using var stream = await download.CreateReadStreamAsync();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        buffer.Position = 0;
        using var parser = new TextFieldParser(buffer)
        {
            Delimiters = [","],
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false,
        };
        var records = new List<string[]>();
        while (!parser.EndOfData)
        {
            records.Add(parser.ReadFields()!);
        }

        return records;
    }

    protected async Task AssertStockRowsAsync(ILocator table, params string[] keys)
    {
        var rows = table.GetByRole(AriaRole.Row);
        await Expect(rows).ToHaveCountAsync(keys.Length + 1);
        for (var index = 0; index < keys.Length; index++)
        {
            await Expect(rows.Nth(index + 1).GetByRole(AriaRole.Cell, new() { Name = keys[index], Exact = true }))
                .ToBeVisibleAsync();
        }
    }
}
