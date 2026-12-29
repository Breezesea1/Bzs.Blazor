using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GuidedWorkspaceBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task ResizeAndInspectAnotherRecordWithoutLeavingReview(bool chinese, bool narrow)
    {
        BeginBrowserGateTest(GuidedWorkspaceJourney.Describe(chinese, narrow));
        var url = server.Urls.To(DemoCatalogDestinations.GuidedWorkspace,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English);
        await GuidedWorkspaceJourney.OpenAsync(Page, url, chinese, narrow);
        await GuidedWorkspaceJourney.ExerciseAsync(Page, chinese, narrow);
        await GuidedWorkspaceJourney.VerifySettingsAndCopyAsync(Page, chinese, narrow);
        AssertNoUnexpectedBrowserErrors("guided workspace resize and record inspection");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EitherToolbarActionAdvancesExactlyOneStep(bool alternative)
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.GuidedWorkspace, DemoDestinationUrls.English));
        var toolbar = Page.GetByRole(AriaRole.Toolbar, new() { Name = "Handoff actions" });
        var progress = Page.GetByRole(AriaRole.Navigation, new() { Name = "Handoff progress" });
        await Expect(progress.GetByRole(AriaRole.Button, new() { Name = "Prepare" }))
            .ToHaveAttributeAsync("aria-current", "step");
        await Expect(progress.GetByRole(AriaRole.Button, new() { Name = "Ready" })).ToBeDisabledAsync();

        if (alternative)
        {
            var options = toolbar.GetByRole(AriaRole.Button, new() { Name = "Other actions" });
            await Expect(options).ToBeEnabledAsync();
            await options.PressAsync("ArrowDown");
            await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Request specialist review" }).PressAsync("Enter");
            await Expect(Page.GetByRole(AriaRole.Menu, new() { Name = "Other actions" })).ToHaveCountAsync(0);
            await Expect(options).ToBeFocusedAsync();
        }
        else
        {
            var primary = toolbar.GetByRole(AriaRole.Button, new() { Name = "Continue" });
            await Expect(primary).ToBeEnabledAsync();
            await primary.PressAsync("Enter");
        }

        await Expect(progress.GetByRole(AriaRole.Button, new() { Name = "Review", Exact = true }))
            .ToHaveAttributeAsync("aria-current", "step");
        await Expect(progress.GetByRole(AriaRole.Button, new() { Name = "Ready" })).ToBeDisabledAsync();
        await Expect(toolbar.GetByRole(AriaRole.Status)).ToHaveTextAsync(
            alternative ? "Specialist review requested." : "Standard review requested.");
        AssertNoUnexpectedBrowserErrors("guided workspace toolbar");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class GuidedWorkspaceStandaloneBrowserTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task WorkspaceJourneyRunsUnderTheStandaloneBasePath(bool chinese, bool narrow)
    {
        BeginBrowserGateTest(GuidedWorkspaceJourney.Describe(chinese, narrow));
        var url = server.Urls.To(DemoCatalogDestinations.GuidedWorkspace,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English);
        await GuidedWorkspaceJourney.OpenAsync(Page, url, chinese, narrow);
        await GuidedWorkspaceJourney.ExerciseAsync(Page, chinese, narrow);
        await GuidedWorkspaceJourney.VerifySettingsAndCopyAsync(Page, chinese, narrow);
        await Expect(Page).ToHaveURLAsync(url);
        AssertNoUnexpectedBrowserErrors("standalone guided workspace");
    }
}

internal static class GuidedWorkspaceJourney
{
    internal static string Describe(bool chinese, bool narrow) =>
        $"{(chinese ? "zh-Hans" : "en-US")}-{(narrow ? "narrow" : "wide")}";

    internal static async Task OpenAsync(IPage page, string url, bool chinese, bool narrow)
    {
        await page.SetViewportSizeAsync(narrow ? 390 : 1280, 900);
        await page.GotoAsync(url);
        if (narrow)
        {
            await page.EvaluateAsync("() => document.documentElement.style.fontSize = '200%'");
        }

        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = chinese ? "工作区" : "Guided workspace", Level = 1 }))
            .ToBeVisibleAsync();
        await Expect(page.Locator("html")).ToHaveAttributeAsync("lang", chinese ? "zh-Hans" : "en-US");
    }

    internal static async Task ExerciseAsync(IPage page, bool chinese, bool narrow)
    {
        string T(string zh, string en) => chinese ? zh : en;
        var handoff = page.GetByRole(AriaRole.Region, new() { Name = T("设备交接", "Equipment handoff") });
        var handle = handoff.GetByRole(AriaRole.Separator, new() { Name = T("调整交接和记录窗格", "Resize handoff and record panes") });
        await Expect(handle).ToBeVisibleAsync(new() { Timeout = 10_000 });
        var toolbar = handoff.GetByRole(AriaRole.Toolbar, new() { Name = T("交接操作", "Handoff actions") });
        var note = handoff.GetByRole(AriaRole.Textbox, new() { Name = T("交接备注", "Handoff note") });
        var primary = toolbar.GetByRole(AriaRole.Button, new() { Name = T("继续", "Continue") });
        await Expect(primary).ToBeEnabledAsync();
        await note.FillAsync("Bay 3");
        await note.PressAsync("Tab");
        if (chinese)
        {
            var alternatives = toolbar.GetByRole(AriaRole.Button, new() { Name = "其他操作" });
            await alternatives.PressAsync("ArrowDown");
            await page.GetByRole(AriaRole.Menuitem, new() { Name = "申请专项审核" }).PressAsync("Enter");
            await Expect(toolbar.GetByRole(AriaRole.Status)).ToHaveTextAsync("已申请专项审核。");
        }
        else
        {
            await primary.PressAsync("Enter");
        }
        var review = handoff.GetByRole(AriaRole.Button, new() { Name = T("审核", "Review"), Exact = true });
        await Expect(review).ToHaveAttributeAsync("aria-current", "step");

        await Expect(handle).ToHaveAttributeAsync("aria-orientation", narrow ? "horizontal" : "vertical");
        await handle.PressAsync(narrow ? "ArrowDown" : "ArrowRight");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "55");
        await handle.ScrollIntoViewIfNeededAsync();
        var before = await handle.BoundingBoxAsync();
        Assert.NotNull(before);
        var x = before.X + before.Width / 2;
        var y = before.Y + before.Height / 2;
        await page.Mouse.MoveAsync(x, y);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(narrow ? x : x - 70, narrow ? y - 70 : y, new() { Steps = 5 });
        await page.Mouse.UpAsync();
        await Expect(handle).Not.ToHaveAttributeAsync("aria-valuenow", "55");
        var after = await handle.BoundingBoxAsync();
        Assert.NotNull(after);
        Assert.True(narrow ? after.Y < before.Y : after.X < before.X);

        var details = handoff.GetByRole(AriaRole.Button, new() { Name = T("记录详情", "Record details") });
        var history = handoff.GetByRole(AriaRole.Button, new() { Name = T("事件记录", "Event history") });
        await Expect(details).ToHaveAttributeAsync("aria-expanded", "false");
        await details.PressAsync("Enter");
        var values = handoff.GetByRole(AriaRole.Region, new() { Name = T("记录详情", "Record details") });
        await Expect(values).ToContainTextAsync("CAM-24");
        var record = handoff.GetByRole(AriaRole.Combobox, new() { Name = T("设备记录", "Equipment record") });
        await record.SelectOptionAsync("recorder");
        await Expect(values).ToContainTextAsync("REC-17");
        await Expect(values).ToContainTextAsync(T("音频组", "Audio team"));
        await Expect(values).ToContainTextAsync(T("备用电池", "Spare batteries"));
        await Expect(values).ToContainTextAsync("4");

        await history.PressAsync("Enter");
        var events = handoff.GetByRole(AriaRole.Region, new() { Name = T("事件记录", "Event history") })
            .GetByRole(AriaRole.Listitem);
        await Expect(events).ToHaveCountAsync(3);
        await Expect(events.Nth(0)).ToContainTextAsync(T("录音机已登记", "Recorder checked in"));
        await Expect(events.Nth(1)).ToContainTextAsync(T("固件已更新", "Firmware updated"));
        await Expect(events.Nth(2)).ToContainTextAsync(T("电池已打包", "Batteries packed"));
        await Expect(review).ToHaveAttributeAsync("aria-current", "step");
        await Expect(note).ToHaveValueAsync("Bay 3");

        await primary.PressAsync("Enter");
        await Expect(handoff.GetByRole(AriaRole.Button, new() { Name = T("就绪", "Ready"), Exact = true }))
            .ToHaveAttributeAsync("aria-current", "step");
        await Expect(note).ToHaveValueAsync("Bay 3");
    }

    internal static async Task VerifySettingsAndCopyAsync(IPage page, bool chinese, bool narrow)
    {
        string T(string zh, string en) => chinese ? zh : en;
        var layout = page.GetByRole(AriaRole.Combobox, new() { Name = T("窗格布局", "Pane layout") });
        await layout.SelectOptionAsync(narrow ? "Horizontal" : "Vertical");
        var handle = page.GetByRole(AriaRole.Separator, new() { Name = T("调整交接和记录窗格", "Resize handoff and record panes") });
        await Expect(handle).ToHaveAttributeAsync("aria-orientation", narrow ? "vertical" : "horizontal");
        await layout.SelectOptionAsync("Automatic");
        await Expect(handle).ToHaveAttributeAsync("aria-orientation", narrow ? "horizontal" : "vertical");

        await page.GetByRole(AriaRole.Combobox, new() { Name = T("键盘调整幅度", "Keyboard resize step") })
            .SelectOptionAsync("10");
        await handle.PressAsync("Home");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "30");
        await handle.PressAsync(narrow ? "ArrowDown" : "ArrowRight");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "40");

        var usage = page.GetByRole(AriaRole.Region, new() { Name = T("Razor 用法", "Razor usage") });
        var code = usage.GetByLabel("Razor", new() { Exact = true });
        await Expect(code).ToContainTextAsync(T("申请专项审核", "Request specialist review"));
        await Expect(code).ToContainTextAsync("KeyboardStep=\"10\"");
        await Expect(code).ToContainTextAsync("double _paneSize = 40;");
        foreach (var component in new[] { "BzsSplitter", "BzsSplitButton", "BzsStepper", "BzsAccordion", "BzsDescriptions", "BzsStatistic", "BzsTimeline" })
        {
            await Expect(code).ToContainTextAsync($"<{component}");
        }

        var canReadClipboard = page.Context.Browser?.BrowserType.Name == "chromium";
        if (canReadClipboard)
        {
            await page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        }
        await usage.GetByRole(AriaRole.Button, new() { Name = T("复制 Razor", "Copy Razor") }).ClickAsync();
        await Expect(usage.GetByRole(AriaRole.Status)).ToHaveTextAsync(T("已复制 Razor。", "Razor copied."));
        if (canReadClipboard)
        {
            Assert.Equal((await code.TextContentAsync())!.ReplaceLineEndings("\n"),
                (await page.EvaluateAsync<string>("() => navigator.clipboard.readText()")).ReplaceLineEndings("\n"));
        }

        var workspace = page.GetByRole(AriaRole.Article, new() { Name = T("工作区", "Guided workspace") });
        Assert.True(await workspace.EvaluateAsync<bool>(
            """
            article => article.scrollWidth <= article.clientWidth + 1
                && article.getBoundingClientRect().right + window.scrollX <= document.documentElement.clientWidth + 1
            """),
            "The workspace and its controls should fit within the viewport.");
        var widths = await page.EvaluateAsync<int[]>("() => [document.documentElement.scrollWidth, innerWidth]");
        Assert.True(widths[0] <= widths[1] + 1,
            $"The catalog scrolls horizontally ({widths[0]}px for a {widths[1]}px viewport).");
    }
}
