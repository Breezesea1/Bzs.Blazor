using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GridEditBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task KeyboardCellEditKeepsInvalidAndDeclinedDraftsAndReturnsFocus()
    {
        BeginBrowserGateTest();
        var (section, table) = await OpenAsync();
        var cell = NameCell(table, 41);
        await cell.PressAsync("F2");
        var name = section.GetByRole(AriaRole.Textbox, new() { Name = "Name", Exact = true });
        await Expect(name).ToBeFocusedAsync();
        var save = section.GetByRole(AriaRole.Button, new() { Name = "Save edit" });
        await name.FillAsync("");
        await save.ClickAsync();
        await Expect(name).ToBeFocusedAsync();
        await Expect(name).ToHaveAccessibleDescriptionAsync("Enter a name.");
        await Expect(name).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(section.GetByText("Save requests: 0")).ToBeVisibleAsync();

        await name.FillAsync("Reserved");
        await save.ClickAsync();
        await Expect(name).ToHaveAccessibleDescriptionAsync("This name is reserved.");
        await Expect(name).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(name).ToHaveValueAsync("Reserved");
        await Expect(name).ToBeFocusedAsync();
        await Expect(cell).ToContainTextAsync("Invoice");

        await name.FillAsync("Approved invoice");
        await save.ClickAsync();
        await Expect(section.GetByText("Save requests: 2")).ToBeVisibleAsync();
        await Expect(cell).ToContainTextAsync("Approved invoice");
        await Expect(cell).ToBeFocusedAsync();

        await cell.PressAsync("Enter");
        await Expect(name).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await name.FillAsync("Discarded");
        await name.PressAsync("Escape");
        await Expect(cell).ToContainTextAsync("Approved invoice");
        await Expect(cell).ToBeFocusedAsync();
        await Expect(section.GetByText("Save requests: 2")).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Cell editing");
    }

    [Fact]
    public async Task CopyingAnEditableCellOnlyCopiesTheDisplayedValue()
    {
        BeginBrowserGateTest();
        var (section, table) = await OpenAsync();
        var cell = NameCell(table, 41);
        if (BrowserName == "chromium")
        {
            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
            await cell.PressAsync("Control+c");
            await Expect(section.GetByText("Cell copied.", new() { Exact = true })).ToBeVisibleAsync();
            Assert.Equal("Invoice", await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));
        }
        await cell.PressAsync("ArrowRight");
        await Expect(table.GetByRole(AriaRole.Cell).Filter(new() { HasText = "I1" })).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("Copying an editable cell");
    }

    [Fact]
    public async Task RowEditorReportsCrossFieldErrorsAndPreservesOtherRows()
    {
        BeginBrowserGateTest();
        var (section, table) = await OpenAsync();
        await section.GetByLabel("Editing mode").SelectOptionAsync("Row");
        var cell = NameCell(table, 41);
        await table.GetByRole(AriaRole.Button, new() { Name = "Edit row 1", Exact = true }).ClickAsync();
        var name = section.GetByRole(AriaRole.Textbox, new() { Name = "Name", Exact = true });
        var code = section.GetByRole(AriaRole.Textbox, new() { Name = "Code", Exact = true });
        await name.FillAsync("Purchase");
        await code.FillAsync("Q7");
        var save = section.GetByRole(AriaRole.Button, new() { Name = "Save edit" });
        await save.ClickAsync();
        await Expect(name).ToHaveAccessibleDescriptionAsync("The name and code must start with the same letter.");
        await Expect(code).ToHaveAccessibleDescriptionAsync("The name and code must start with the same letter.");
        await Expect(code).ToHaveValueAsync("Q7");
        await Expect(name).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(code).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(name).ToBeFocusedAsync();
        await code.FillAsync("P7");
        await save.ClickAsync();
        await Expect(cell).ToContainTextAsync("Purchase");
        await Expect(table.GetByRole(AriaRole.Cell, new() { Name = "P7", Exact = true })).ToBeVisibleAsync();
        await Expect(cell).ToBeFocusedAsync();
        await Expect(NameCell(table, 42)).ToContainTextAsync("Credit");
        AssertNoUnexpectedBrowserErrors("Row editing");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RowEditReturnsToItsKeyedCellAfterTheColumnOrderChanges(bool save)
    {
        BeginBrowserGateTest();
        var (section, table) = await OpenAsync();
        await section.GetByLabel("Editing mode").SelectOptionAsync("Row");
        var cell = table.GetByRole(AriaRole.Row).Filter(new() { HasText = "Invoice" })
            .GetByRole(AriaRole.Cell).Filter(new() { HasText = "Invoice" });
        await cell.PressAsync("F2");
        var name = section.GetByRole(AriaRole.Textbox, new() { Name = "Name", Exact = true });
        await name.FillAsync("Invoice corrected");
        await section.GetByLabel("Show code before name").CheckAsync();
        await Expect(table.GetByRole(AriaRole.Columnheader).Nth(1)).ToContainTextAsync("Code");
        await Expect(name).ToHaveValueAsync("Invoice corrected");
        if (save)
            await section.GetByRole(AriaRole.Button, new() { Name = "Save edit" }).ClickAsync();
        else
            await name.PressAsync("Escape");
        await Expect(cell).ToHaveTextAsync(save ? "Invoice corrected" : "Invoice");
        await Expect(cell).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("Row edit across an accepted reorder");
    }

    [Fact]
    public async Task MixedBatchAcceptsOneRowAndRetriesOnlyTheConflictAndFailure()
    {
        BeginBrowserGateTest();
        var (section, table) = await OpenAsync();
        await section.GetByLabel("Editing mode").SelectOptionAsync("Batch");
        var review = section.GetByRole(AriaRole.Region, new() { Name = "Pending edits" });
        var name = section.GetByRole(AriaRole.Textbox, new() { Name = "Name", Exact = true });
        var stage = section.GetByRole(AriaRole.Button, new() { Name = "Stage edit" });
        var values = new[] { "Invoice approved", "Credit approved", "Delivery approved", "Return approved" };
        for (var index = 0; index < values.Length; index++)
        {
            await table.GetByRole(AriaRole.Button, new() { Name = $"Edit row {index + 1}", Exact = true }).ClickAsync();
            await name.FillAsync(values[index]);
            await stage.ClickAsync();
        }

        await Expect(review.GetByText("Invoice → Invoice approved")).ToBeVisibleAsync();
        await review.GetByRole(AriaRole.Button, new() { Name = "Discard edit for 44" }).ClickAsync();
        var save = review.GetByRole(AriaRole.Button, new() { Name = "Save batch" });
        await save.ClickAsync();
        await Expect(review.GetByText("Accepted records: 41")).ToBeVisibleAsync();
        await Expect(review.GetByText("Conflict", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(review.GetByText("Failed", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(NameCell(table, 41)).ToContainTextAsync("Invoice approved");
        await Expect(NameCell(table, 42)).Not.ToContainTextAsync("Credit approved");
        await Expect(NameCell(table, 43)).Not.ToContainTextAsync("Delivery approved");

        await review.GetByRole(AriaRole.Button, new() { Name = "Revise edit for 42" }).ClickAsync();
        var code = section.GetByRole(AriaRole.Textbox, new() { Name = "Code", Exact = true });
        await Expect(code).ToBeFocusedAsync();
        await Expect(code).ToHaveAccessibleDescriptionAsync("This record now uses code C4.");
        await code.FillAsync("C4");
        await stage.ClickAsync();
        await save.ClickAsync();
        await Expect(section.GetByText("Last batch: 42, 43")).ToBeVisibleAsync();
        await Expect(review.GetByText("No pending edits")).ToBeVisibleAsync();
        await Expect(NameCell(table, 42)).ToContainTextAsync("Credit approved");
        await Expect(NameCell(table, 43)).ToContainTextAsync("Delivery approved");
        await Expect(NameCell(table, 44)).Not.ToContainTextAsync("Return approved");
        AssertNoUnexpectedBrowserErrors("Batch editing");
    }

    [Theory]
    [InlineData("server")]
    [InlineData("webassembly")]
    [InlineData("auto")]
    public async Task ChineseEditorUsesLocalizedControlsAndSavesThroughTheInteractiveHost(string mode)
    {
        BeginBrowserGateTest(mode);
        var address = server.Urls.ProductivityRenderMode(mode, DemoDestinationUrls.Chinese);
        await Page.GotoAsync(address + (address.Contains('?') ? "&" : "?") + "gridEditing=true");
        var section = Page.GetByRole(AriaRole.Region, new() { Name = "数据网格编辑" });
        var table = section.GetByRole(AriaRole.Table, new() { Name = "可编辑发票" });
        await Expect(table).ToHaveAttributeAsync("data-bzs-grid-keyboard-ready", "true");
        await table.GetByRole(AriaRole.Button, new() { Name = "编辑第 1 行的名称" }).ClickAsync();
        var field = section.GetByRole(AriaRole.Textbox, new() { Name = "名称" });
        await Expect(field).ToBeFocusedAsync();
        await field.FillAsync("已核准发票");
        await section.GetByRole(AriaRole.Button, new() { Name = "保存编辑" }).ClickAsync();
        await Expect(NameCell(table, 41)).ToContainTextAsync("已核准发票");
        AssertNoUnexpectedBrowserErrors("Chinese edit");
    }

    private async Task<(ILocator Section, ILocator Table)> OpenAsync()
    {
        var address = server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English);
        await Page.GotoAsync(address + (address.Contains('?') ? "&" : "?") + "gridEditing=true");
        var section = Page.GetByRole(AriaRole.Region, new() { Name = "Grid editing" });
        var table = section.GetByRole(AriaRole.Table, new() { Name = "Editable invoices" });
        await Expect(table).ToHaveAttributeAsync("data-bzs-grid-keyboard-ready", "true");
        return (section, table);
    }

    private ILocator NameCell(ILocator table, int key) => table.GetByRole(AriaRole.Row)
        .Filter(new() { Has = Page.GetByRole(AriaRole.Cell, new() { Name = key.ToString(System.Globalization.CultureInfo.InvariantCulture), Exact = true }) })
        .GetByRole(AriaRole.Cell).Nth(1);
}
