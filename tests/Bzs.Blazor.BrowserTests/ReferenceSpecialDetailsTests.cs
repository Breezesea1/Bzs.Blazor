using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceSpecialTests
{
    [Fact]
    public async Task CommandPaletteSearchesAndCanLockExport()
    {
        var (preview, setting) = await OpenExampleAsync("command-palette", "Command palette", "Lock exporting");
        var open = Named(preview, AriaRole.Button, "Open commands");
        var dialog = Named(preview, AriaRole.Dialog, "Document commands");
        var search = Named(dialog, AriaRole.Combobox, "Search commands");
        await open.ClickAsync();
        await Expect(search).ToBeFocusedAsync();
        await search.FillAsync("export");
        await Expect(Named(dialog, AriaRole.Option, "Export report")).ToBeEnabledAsync();
        await search.PressAsync("Enter");
        await Expect(dialog).ToBeHiddenAsync();
        await Expect(Text(preview, "Last command · Export report")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await open.ClickAsync();
        await Expect(Named(dialog, AriaRole.Option, "Export report")).ToBeDisabledAsync();
        await search.FillAsync("review");
        await search.PressAsync("Enter");
        await Expect(Text(preview, "Last command · Review draft")).ToBeVisibleAsync();
        await Expect(dialog).ToBeHiddenAsync();
        AssertNoUnexpectedBrowserErrors("command palette reference");
    }

    [Fact]
    public async Task DockInvokesActionsAndCanDisableApproval()
    {
        var (preview, setting) = await OpenExampleAsync("dock", "Dock", "Disable approval");
        var approve = Named(preview, AriaRole.Button, "Approve draft");
        var find = Named(preview, AriaRole.Button, "Find document");
        await approve.PressAsync("Enter");
        await Expect(Text(preview, "Last action · Approve draft")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(approve).ToBeDisabledAsync();
        await find.PressAsync("Space");
        await Expect(Text(preview, "Last action · Find document")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DescriptionsReflectsEditsAndCanRevealTheOwner()
    {
        var (preview, setting) = await OpenExampleAsync("descriptions", "Descriptions", "Show the owner");
        var release = Named(preview, AriaRole.Textbox, "Release name");
        await Expect(Text(preview, "Owner")).ToHaveCountAsync(0);
        await release.FillAsync("Harbor");
        await release.PressAsync("Tab");
        await Expect(Text(preview, "Harbor")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(Text(preview, "Owner")).ToBeVisibleAsync();
        await Expect(Text(preview, "Platform team")).ToBeVisibleAsync();
        await Expect(Text(preview, "Harbor")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DescriptionItemCanSwitchFromTextToACodeTemplate()
    {
        var (preview, setting) = await OpenExampleAsync("description-item", "Description item", "Show a code template");
        var batch = Named(preview, AriaRole.Textbox, "Edit batch code");
        await batch.FillAsync("BX-37");
        await batch.PressAsync("Tab");
        await Expect(Text(preview, "BX-37")).ToBeVisibleAsync();
        await Expect(Text(preview, "Internal batch identifier")).ToHaveCountAsync(0);

        await setting.ClickAsync();
        await Expect(Text(preview, "Internal batch identifier")).ToBeVisibleAsync();
        await Expect(Text(preview, "BX-37")).ToBeVisibleAsync();
        await batch.FillAsync("BX-42");
        await batch.PressAsync("Tab");
        await Expect(Text(preview, "BX-42")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task StatisticFormatsTheEditedValueWithOptionalDecimals()
    {
        var (preview, setting) = await OpenExampleAsync("statistic", "Statistic", "Show two decimal places");
        var weight = Named(preview, AriaRole.Spinbutton, "Recorded weight");
        await weight.FillAsync("45.25");
        await weight.PressAsync("Tab");
        await Expect(Text(preview, "45 kg")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(Text(preview, "45.25 kg")).ToBeVisibleAsync();
        await weight.FillAsync("52.5");
        await weight.PressAsync("Tab");
        await Expect(Text(preview, "52.50 kg")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task TimelineAddsAnEventAndCanRenderCompactClockTimes()
    {
        var (preview, setting) = await OpenExampleAsync("timeline", "Timeline", "Show clock times only");
        var dispatch = Named(preview, AriaRole.Button, "Record dispatch");
        await Expect(Text(preview, "2026-03-12 09:00")).ToBeVisibleAsync();
        await Expect(Text(preview, "Order dispatched")).ToHaveCountAsync(0);
        await dispatch.PressAsync("Enter");
        await Expect(Text(preview, "Order dispatched")).ToBeVisibleAsync();
        await Expect(Text(preview, "2026-03-12 14:30")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(Text(preview, "09:00")).ToBeVisibleAsync();
        await Expect(Text(preview, "14:30")).ToBeVisibleAsync();
        await Expect(Text(preview, "Order dispatched")).ToBeVisibleAsync();
    }
}
