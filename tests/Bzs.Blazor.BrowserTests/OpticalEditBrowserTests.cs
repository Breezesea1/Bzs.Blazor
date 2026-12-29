using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class OpticalEditBrowserTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task LateDialogActivationRespectsAChoiceAlreadyFocusedByTheUser()
    {
        BeginBrowserGateTest();
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/Dialog/BzsDialog*.js*", async route =>
        {
            requested.TrySetResult();
            await release.Task;
            await route.ContinueAsync();
        });
        try
        {
            await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.OpticalEdit, DemoDestinationUrls.English));
            var edit = Page.GetByRole(AriaRole.Button, new() { Name = "Edit record 1", Exact = true });
            await Expect(edit).ToBeEnabledAsync();
            await edit.PressAsync("Enter");
            await requested.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var dialog = Page.GetByRole(AriaRole.Dialog);
            var selector = dialog.GetByRole(AriaRole.Combobox, new() { Name = "Status" });
            await selector.FocusAsync();
            await Expect(selector).ToBeFocusedAsync();
            release.TrySetResult();
            await Page.WaitForFunctionAsync("() => document.body.style.overflow === 'hidden'");
            await Expect(selector).ToBeFocusedAsync(new() { Timeout = 3_000 });
            await Page.Keyboard.PressAsync("ArrowDown");
            await Expect(Page.GetByRole(AriaRole.Listbox)).ToBeVisibleAsync();
            await Page.Keyboard.PressAsync("ArrowDown");
            await Page.Keyboard.PressAsync("Enter");
            await Expect(selector).ToContainTextAsync("Approved");
            await Page.Keyboard.PressAsync("Escape");
            await Expect(dialog).ToHaveCountAsync(0);
            await Expect(edit).ToBeFocusedAsync();
            AssertNoUnexpectedBrowserErrors("dialog activation after early focus");
        }
        finally
        {
            release.TrySetResult();
            await Page.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
        }
    }

    [Fact]
    public async Task OpeningTheStatusListUnderAStationaryPointerKeepsTheKeyboardChoice()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(640, 960);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.OpticalEdit, DemoDestinationUrls.English));
        var edit = Page.GetByRole(AriaRole.Button, new() { Name = "Edit record 1", Exact = true });
        await Expect(edit).ToBeEnabledAsync();
        await edit.PressAsync("Enter");
        await Expect(Page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Textbox, new() { Name = "Note" })).ToBeFocusedAsync();
        var selector = Page.GetByRole(AriaRole.Dialog).GetByRole(AriaRole.Combobox, new() { Name = "Status" });
        var last = Page.GetByRole(AriaRole.Option, new() { Name = "On hold", Exact = true });
        await selector.PressAsync("ArrowDown");
        await Expect(last).ToBeVisibleAsync();
        var bounds = await last.BoundingBoxAsync();
        Assert.NotNull(bounds);
        await selector.PressAsync("Escape");
        await Expect(last).ToHaveCountAsync(0);

        // The next opening covers the pointer without the user moving it.
        await Page.Mouse.MoveAsync(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        await selector.PressAsync("ArrowDown");
        await Expect(last).ToBeVisibleAsync();
        await Expect(last.And(Page.Locator(":hover"))).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("ArrowDown");
        await Page.Keyboard.PressAsync("Enter");
        await Expect(selector).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(selector).ToContainTextAsync("Approved", new() { Timeout = 5_000 });

        await selector.PressAsync("ArrowDown");
        await last.ClickAsync();
        await Expect(selector).ToContainTextAsync("On hold");
        AssertNoUnexpectedBrowserErrors("keyboard choice beneath a stationary pointer");
    }

    [Fact]
    public async Task ScrollingToTheEndWhileTheGridModuleLoadsReachesTheLastRecord()
    {
        BeginBrowserGateTest();
        var requested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/DataGrid/BzsDataGrid*.js*", async route =>
        {
            requested.TrySetResult();
            await resume.Task;
            await route.ContinueAsync();
        });
        try
        {
            await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.OpticalEdit, DemoDestinationUrls.English));
            await requested.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var grid = Page.GetByRole(AriaRole.Table, new() { Name = "Inspection records" });
            var viewport = Page.GetByRole(AriaRole.Region, new() { Name = "Scrollable rows" });
            await Expect(grid.GetByRole(AriaRole.Button, new() { Name = "Edit record 1", Exact = true })).ToBeEnabledAsync();
            await Expect(grid.GetByRole(AriaRole.Cell, new() { Name = "2048", Exact = true })).ToHaveCountAsync(0);
            await viewport.EvaluateAsync("el => el.scrollTop = el.scrollHeight");
            Assert.True(await viewport.EvaluateAsync<bool>("el => el.scrollTop > 0"));
            resume.TrySetResult();
            await Expect(grid.GetByRole(AriaRole.Cell, new() { Name = "2048", Exact = true }))
                .ToBeInViewportAsync(new() { Timeout = 5000 });
            AssertNoUnexpectedBrowserErrors("scroll during a delayed grid import");
        }
        finally
        {
            resume.TrySetResult();
            await Page.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
        }
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task AKeyboardEditReturnsToTheDistantRecordAndItsReorderedLayout(bool chinese, bool glassEnabled)
    {
        var culture = chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English;
        BeginBrowserGateTest($"{culture}-{(glassEnabled ? "glass" : "solid")}");
        var url = server.Urls.To(DemoCatalogDestinations.OpticalEdit, culture);
        await Page.GotoAsync(url);
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", culture);
        await OpticalEditJourney.RunAsync(Page, chinese, glassEnabled, output);
        await Expect(Page).ToHaveURLAsync(url);
        AssertNoUnexpectedBrowserErrors("optical grid edit");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class OpticalEditStandaloneBrowserTests(StandaloneWebAssemblyFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(true, false)]
    public async Task TheSameJourneyWorksUnderTheStandaloneCatalogBasePath(bool chinese, bool glassEnabled)
    {
        var culture = chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English;
        BeginBrowserGateTest($"{culture}-{(glassEnabled ? "glass" : "solid")}");
        await Page.GotoAsync(server.Urls.Root(culture));
        var title = chinese ? "光学表格编辑" : "Optical grid edit";
        var destination = Page.GetByRole(AriaRole.Navigation).GetByRole(AriaRole.Link, new() { Name = title, Exact = true });
        await destination.ClickAsync();
        var url = server.Urls.To(DemoCatalogDestinations.OpticalEdit, culture);
        await Expect(Page).ToHaveURLAsync(url);
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", culture);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = title, Level = 1 })).ToBeVisibleAsync();
        await OpticalEditJourney.RunAsync(Page, chinese, glassEnabled, output);
        AssertNoUnexpectedBrowserErrors("standalone optical grid edit");
    }
}

internal static class OpticalEditJourney
{
    internal static async Task RunAsync(IPage page, bool chinese, bool glassEnabled, ITestOutputHelper output)
    {
        string T(string zh, string en) => chinese ? zh : en;
        var grid = page.GetByRole(AriaRole.Table, new() { Name = T("检验记录", "Inspection records") });
        await Expect(grid).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var viewport = page.GetByRole(AriaRole.Region, new() { Name = T("可滚动的数据行", "Scrollable rows") });
        var first = grid.GetByRole(AriaRole.Cell, new() { Name = "1", Exact = true });
        var id = grid.GetByRole(AriaRole.Cell, new() { Name = "2048", Exact = true });
        await Expect(grid.GetByRole(AriaRole.Button, new() { Name = T("编辑记录 1", "Edit record 1"), Exact = true }))
            .ToBeEnabledAsync();
        var materialSwitch = page.GetByRole(AriaRole.Switch, new() { Name = T("玻璃材质", "Glass surfaces") });
        await Expect(materialSwitch).ToBeCheckedAsync();
        if (!glassEnabled)
        {
            await materialSwitch.PressAsync("Space");
            await Expect(materialSwitch).Not.ToBeCheckedAsync();
        }
        await Expect(first).ToBeInViewportAsync();
        await viewport.EvaluateAsync("el => el.scrollTop = el.scrollHeight");
        await Expect(id).ToBeInViewportAsync();
        await Expect(first).ToHaveCountAsync(0);

        var record = grid.GetByRole(AriaRole.Row).Filter(new()
        {
            Has = page.GetByRole(AriaRole.Cell, new() { Name = "2048", Exact = true }),
        });
        var selected = record.GetByRole(AriaRole.Checkbox, new() { Name = T("选择记录 2048", "Select record 2048") });
        await selected.CheckAsync();
        var note = T("备注", "Note");
        var status = T("状态", "Status");
        var moveNote = grid.GetByRole(AriaRole.Button, new() { Name = T("移动备注列", "Move Note column") });
        var headers = grid.GetByRole(AriaRole.Columnheader);
        await Expect(headers.Nth(2)).ToContainTextAsync(note);
        await moveNote.PressAsync("ArrowRight");
        await Expect(headers.Nth(2)).ToContainTextAsync(status);
        await Expect(headers.Nth(3)).ToContainTextAsync(note);

        var edit = record.GetByRole(AriaRole.Button, new() { Name = T("编辑记录 2048", "Edit record 2048") });
        await edit.PressAsync("Enter");
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = T("编辑记录 2048", "Edit record 2048") });
        var editor = dialog.GetByRole(AriaRole.Textbox, new() { Name = note });
        var selector = dialog.GetByRole(AriaRole.Combobox, new() { Name = status });
        var approved = T("已通过", "Approved");
        await Expect(editor).ToBeFocusedAsync();
        await selector.PressAsync("ArrowDown");
        await Expect(page.GetByRole(AriaRole.Listbox)).ToBeVisibleAsync();
        await page.Keyboard.PressAsync("ArrowDown");
        await page.Keyboard.PressAsync("Enter");
        await Expect(selector).ToContainTextAsync(approved);
        await Expect(selector).ToBeFocusedAsync();

        await editor.FillAsync(" R ");
        await editor.PressAsync("Enter");
        var error = T("备注至少需要 4 个字符。", "Enter at least 4 characters for the note.");
        await Expect(editor).ToHaveAttributeAsync("aria-invalid", "true", new() { Timeout = 5_000 });
        await Expect(editor).ToHaveAccessibleDescriptionAsync(error);
        await Expect(editor).ToBeFocusedAsync();

        const string fallback = "blur(18px) saturate(1.35)";
        var supportsBackdrop = await page.EvaluateAsync<bool>("() => CSS.supports('backdrop-filter', 'blur(1px)')");
        var supportsOptics = glassEnabled && await page.EvaluateAsync<bool>(
            "() => !!document.createElement('canvas').getContext('webgl', { alpha: false, antialias: false, depth: false, stencil: false })");
        output.WriteLine($"Browser engine: {page.Context.Browser?.BrowserType.Name}.");
        output.WriteLine(glassEnabled
            ? $"WebGL available: {supportsOptics}. Backdrop filter available: {supportsBackdrop}."
            : "Glass disabled. The dialog is checked for an opaque fill before accepting the edit.");
        await Expect(dialog).ToHaveCSSAsync("backdrop-filter", glassEnabled && !supportsOptics && supportsBackdrop ? fallback : "none");
        var source = dialog.GetByRole(AriaRole.Button, new() { Name = T("移除光学背景", "Remove optical background") });
        await Expect(source).ToBeEnabledAsync();
        await editor.EvaluateAsync("input => input.setSelectionRange(1, 2)");
        await editor.PressAsync("Alt+l");
        await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = T("恢复光学背景", "Restore optical background") }))
            .ToBeVisibleAsync();
        await Expect(dialog).ToHaveCSSAsync("backdrop-filter", glassEnabled && supportsBackdrop ? fallback : "none");
        if (!glassEnabled)
        {
            Assert.Equal(255, await dialog.EvaluateAsync<int>("""
                element => {
                    const canvas = document.createElement('canvas');
                    const context = canvas.getContext('2d');
                    context.fillStyle = getComputedStyle(element).backgroundColor;
                    context.fillRect(0, 0, 1, 1);
                    return context.getImageData(0, 0, 1, 1).data[3];
                }
                """));
        }
        await Expect(editor).ToBeFocusedAsync();
        await Expect(editor).ToHaveValueAsync(" R ");
        Assert.Equal(new[] { 1, 2 }, await editor.EvaluateAsync<int[]>("input => [input.selectionStart, input.selectionEnd]"));
        await Expect(selector).ToContainTextAsync(approved);
        await Expect(editor).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(editor).ToHaveAccessibleDescriptionAsync(error);
        await Expect(dialog.GetByRole(AriaRole.Alert)).ToHaveTextAsync(error);
        var axe = await page.RunCatalogAxeAsync();
        var violations = axe.Violations
            .Where(violation => violation.Impact is "critical" or "serious")
            .Select(violation => $"{violation.Id}: {string.Join(", ", violation.Nodes.Select(node => node.Target))}");
        Assert.Empty(violations);

        await editor.FillAsync("Lens aligned");
        await Expect(editor).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await editor.PressAsync("Enter");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(edit).ToBeFocusedAsync();
        await Expect(id).ToBeInViewportAsync();
        await Expect(selected).ToBeCheckedAsync();
        await Expect(headers.Nth(2)).ToContainTextAsync(status);
        await Expect(headers.Nth(3)).ToContainTextAsync(note);
        await Expect(record.GetByRole(AriaRole.Cell, new() { Name = approved })).ToBeVisibleAsync();
        await Expect(record.GetByRole(AriaRole.Cell, new() { Name = "Lens aligned" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Status, new() { Name = T("保存结果", "Save result") }))
            .ToHaveTextAsync(T("已保存记录 2048。已接受的保存次数：1。", "Record 2048 saved. Accepted saves: 1."));
    }
}
