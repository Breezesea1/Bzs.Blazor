using Bzs.Blazor.Site.Client;
using Deque.AxeCore.Playwright;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class BatchDetailsBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KeyboardInspectionShowsTheSharedRecordAndRestoresDisclosureFocus(bool chinese)
    {
        BeginBrowserGateTest(chinese ? "zh-Hans" : "en-US");
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.BatchDetails,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English));
        await BatchDetailsJourney.InspectAsync(Page, chinese);
        AssertNoUnexpectedBrowserErrors("Batch details keyboard inspection");
    }

    [Fact]
    public async Task StaticSummaryKeepsTheTotalsVisibleAndDisablesInactiveGroupActions()
    {
        var page = await NewObservedPageAsync(new() { JavaScriptEnabled = false });
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.BatchDetails, DemoDestinationUrls.English));
        var summary = page.GetByRole(AriaRole.Table, new() { Name = "Area summary" });
        var north = summary.GetByRole(AriaRole.Button, new() { Name = "North (2)", Exact = true });
        await Expect(summary.GetByRole(AriaRole.Rowheader).GetByText("30", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(summary.GetByRole(AriaRole.Cell, new() { Name = "Shelf A", Exact = true })).ToBeVisibleAsync();
        await Expect(north).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(north).ToBeDisabledAsync(new() { Timeout = 3000 });
        AssertNoUnexpectedBrowserErrors("Static grouped summary");
    }

    [Fact]
    public async Task BatchSavesAcceptedRowsAndRetriesOnlyTheConflictAtNarrowWidth()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.BatchDetails, DemoDestinationUrls.English));
        await BatchDetailsJourney.CorrectAsync(Page, chinese: false);
        AssertNoUnexpectedBrowserErrors("Batch details correction and retry");
        var scan = await Page.RunAxe();
        var findings = scan.Violations.Where(violation => violation.Impact is "critical" or "serious")
            .Select(violation => $"{violation.Id}: {string.Join(", ", violation.Nodes.Select(node => node.Target))}");
        Assert.Empty(findings);
    }

    [Fact]
    public async Task ChangingTheSummaryMeasureUpdatesTheCopyableExample()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.BatchDetails, DemoDestinationUrls.English));
        await BatchDetailsJourney.CopyAverageExampleAsync(Page, chinese: false);
        AssertNoUnexpectedBrowserErrors("Batch details Razor copy");
    }
}

internal static class BatchDetailsJourney
{
    internal static async Task InspectAsync(IPage page, bool chinese)
    {
        var tree = page.GetByRole(AriaRole.Treegrid, new() { Name = chinese ? "库存层级" : "Stock hierarchy" });
        await Expect(tree).ToHaveAttributeAsync("data-bzs-grid-tree-ready", "true");
        var station = TreeRow(page, tree, chinese ? "北区货站" : "North station");
        var shelf = TreeRow(page, tree, chinese ? "货架 A" : "Shelf A");
        await station.PressAsync("ArrowRight");
        await Expect(station).ToHaveAttributeAsync("aria-expanded", "true");
        await station.PressAsync("ArrowRight");
        await Expect(shelf).ToBeFocusedAsync();
        await Expect(shelf).ToHaveAttributeAsync("aria-level", "2");

        var disclosure = shelf.GetByRole(AriaRole.Button, new() { Name = chinese ? "显示货架 A的详情" : "Show details for Shelf A" });
        await disclosure.PressAsync("Enter");
        await Expect(tree.GetByText("102 · A-02 · 20", new() { Exact = true })).ToBeVisibleAsync();
        var collapse = shelf.GetByRole(AriaRole.Button, new() { Name = chinese ? "隐藏货架 A的详情" : "Hide details for Shelf A" });
        await collapse.PressAsync("Space");
        await Expect(disclosure).ToBeFocusedAsync();
        await Expect(disclosure).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(tree.GetByText("102 · A-02 · 20", new() { Exact = true })).ToHaveCountAsync(0);

        await shelf.PressAsync("ArrowLeft");
        await Expect(station).ToBeFocusedAsync();
        await station.PressAsync("ArrowLeft");
        await Expect(shelf).ToHaveCountAsync(0);
        await Expect(station).ToBeFocusedAsync();
    }

    internal static async Task CorrectAsync(IPage page, bool chinese, bool average = false)
    {
        string T(string zh, string en) => chinese ? zh : en;
        var corrections = page.GetByRole(AriaRole.Region, new() { Name = T("批量修正", "Batch corrections"), Exact = true });
        var grid = corrections.GetByRole(AriaRole.Table, new() { Name = T("可修正的库存记录", "Stock corrections") });
        var summary = page.GetByRole(AriaRole.Table, new() { Name = T("分区汇总", "Area summary") });
        var north = summary.GetByRole(AriaRole.Button, new() { Name = T("北区（2）", "North (2)"), Exact = true });
        var south = summary.GetByRole(AriaRole.Button, new() { Name = T("南区（2）", "South (2)"), Exact = true });
        var northHeader = summary.GetByRole(AriaRole.Rowheader).Filter(new()
        {
            Has = page.GetByRole(AriaRole.Button, new() { Name = T("北区（2）", "North (2)"), Exact = true }),
        });
        var southHeader = summary.GetByRole(AriaRole.Rowheader).Filter(new()
        {
            Has = page.GetByRole(AriaRole.Button, new() { Name = T("南区（2）", "South (2)"), Exact = true }),
        });

        await Expect(northHeader.GetByText(average ? "15" : "30", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(southHeader.GetByText(average ? "6" : "12", new() { Exact = true })).ToBeVisibleAsync();
        // The totals can already be read in prerendered HTML.
        await Expect(north).ToBeEnabledAsync();
        await north.PressAsync("Space");
        await Expect(north).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(north).ToBeFocusedAsync();
        await north.PressAsync("Enter");
        await Expect(north).ToHaveAttributeAsync("aria-expanded", "true");

        await Expect(grid).ToHaveAttributeAsync("data-bzs-grid-keyboard-ready", "true");
        var field = corrections.GetByRole(AriaRole.Textbox, new() { Name = T("数量", "Units"), Exact = true });
        var stage = corrections.GetByRole(AriaRole.Button, new() { Name = T("暂存编辑", "Stage edit"), Exact = true });
        await StageAsync(101, "10", "12");
        await StageAsync(102, "20", "4");
        await StageAsync(103, "7", "9");

        var review = corrections.GetByRole(AriaRole.Region, new() { Name = T("待提交的编辑", "Pending edits") });
        var submit = review.GetByRole(AriaRole.Button, new() { Name = T("批量保存", "Save batch") });
        await Expect(review.GetByText("20 → 4", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(northHeader.GetByText(average ? "15" : "30", new() { Exact = true })).ToBeVisibleAsync();
        await submit.PressAsync("Enter");
        await Expect(review.GetByRole(AriaRole.Status)).ToHaveTextAsync(T("已接受记录：101, 103", "Accepted records: 101, 103"));
        await Expect(review).ToBeFocusedAsync();
        await Expect(review.GetByText(T("冲突", "Conflict"), new() { Exact = true })).ToBeVisibleAsync();
        await Expect(northHeader.GetByText(average ? "16" : "32", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(southHeader.GetByText(average ? "7" : "14", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Row(102).GetByText("20", new() { Exact = true })).ToBeVisibleAsync();

        var revise = review.GetByRole(AriaRole.Button, new() { Name = T("修改记录 102 的编辑", "Revise edit for 102") });
        await revise.PressAsync("Enter");
        await Expect(field).ToBeFocusedAsync();
        await Expect(field).ToHaveValueAsync("4");
        await Expect(field).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(field).ToHaveAccessibleDescriptionAsync(T("货架 A 至少要保留 6 件库存。", "Shelf A must retain at least 6 units."));

        await page.SetViewportSizeAsync(390, 820);
        await Expect(field).ToBeFocusedAsync();
        await field.PressAsync("Tab");
        await Expect(stage).ToBeFocusedAsync();
        await stage.PressAsync("Shift+Tab");
        await Expect(field).ToBeFocusedAsync();
        await Expect(field).ToBeInViewportAsync();
        await field.FillAsync("24");
        await stage.PressAsync("Enter");
        await Expect(revise).ToBeFocusedAsync();
        await submit.PressAsync("Enter");
        await Expect(review.GetByRole(AriaRole.Status)).ToHaveTextAsync(T("已接受记录：102", "Accepted records: 102"));
        await Expect(review).ToBeFocusedAsync();
        await Expect(review.GetByText(T("没有待提交的编辑", "No pending edits"))).ToBeVisibleAsync();
        await Expect(corrections.GetByRole(AriaRole.Status, new() { Name = T("上次提交", "Last submission") }))
            .ToHaveTextAsync(T("上次提交：102", "Last submission: 102"));
        await Expect(northHeader.GetByText(average ? "18" : "36", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(southHeader.GetByText(average ? "7" : "14", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Row(102).GetByText("24", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Row(104).GetByText("5", new() { Exact = true })).ToBeVisibleAsync();

        var tree = page.GetByRole(AriaRole.Treegrid, new() { Name = T("库存层级", "Stock hierarchy") });
        await TreeRow(page, tree, T("北区货站", "North station")).PressAsync("ArrowRight");
        await TreeRow(page, tree, T("货架 A", "Shelf A")).GetByRole(AriaRole.Button, new() { Name = T("显示货架 A的详情", "Show details for Shelf A") })
            .PressAsync("Enter");
        await Expect(tree.GetByText("102 · A-02 · 24", new() { Exact = true })).ToBeVisibleAsync();

        ILocator Row(int key) => grid.GetByRole(AriaRole.Row)
            .Filter(new() { Has = page.GetByRole(AriaRole.Cell, new() { Name = key.ToString(System.Globalization.CultureInfo.InvariantCulture), Exact = true }) });

        async Task StageAsync(int key, string original, string amount)
        {
            var cell = Row(key).GetByRole(AriaRole.Cell).Filter(new() { Has = page.GetByText(original, new() { Exact = true }) });
            await cell.PressAsync("F2");
            await Expect(field).ToBeFocusedAsync();
            await field.FillAsync(amount);
            await stage.PressAsync("Enter");
            await Expect(cell).ToBeFocusedAsync();
        }
    }

    internal static async Task CopyAverageExampleAsync(IPage page, bool chinese)
    {
        string T(string zh, string en) => chinese ? zh : en;
        var measure = page.GetByRole(AriaRole.Combobox, new() { Name = T("汇总方式", "Summary measure") });
        var usage = page.GetByRole(AriaRole.Region, new() { Name = T("Razor 用法", "Razor usage") });
        var source = usage.GetByLabel("Razor", new() { Exact = true });
        var copy = usage.GetByRole(AriaRole.Button, new() { Name = T("复制 Razor", "Copy Razor") });
        await Expect(copy).ToBeEnabledAsync();
        await Expect(source).ToContainTextAsync("= BzsDataGridAggregate.Sum;");
        await measure.SelectOptionAsync("Average");
        await Expect(source).ToContainTextAsync("= BzsDataGridAggregate.Average;");
        await Expect(page.GetByRole(AriaRole.Table, new() { Name = T("分区汇总", "Area summary") })
            .GetByRole(AriaRole.Rowheader).GetByText("15", new() { Exact = true })).ToBeVisibleAsync();

        var canReadClipboard = page.Context.Browser?.BrowserType.Name == "chromium";
        if (canReadClipboard)
        {
            await page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        }

        await copy.ClickAsync();
        await Expect(usage.GetByRole(AriaRole.Status)).ToHaveTextAsync(T("已复制 Razor。", "Razor copied."));
        if (canReadClipboard)
        {
            Assert.Equal((await source.TextContentAsync())!.ReplaceLineEndings("\n"),
                (await page.EvaluateAsync<string>("() => navigator.clipboard.readText()")).ReplaceLineEndings("\n"));
        }
    }

    private static ILocator TreeRow(IPage page, ILocator tree, string name) => tree.GetByRole(AriaRole.Row)
        .Filter(new() { Has = page.GetByText(name, new() { Exact = true }) });
}
