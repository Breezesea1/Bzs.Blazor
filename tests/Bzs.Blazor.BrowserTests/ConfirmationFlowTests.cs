using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ConfirmationFlowTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task FocusingAPanelBeforeItsInteractiveActivationStillReturnsToTheInitiator()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.TaskNotifications, DemoDestinationUrls.English));
        var launch = Page.GetByRole(AriaRole.Button, new() { Name = "Prepare report", Exact = true });
        await Expect(launch).ToBeEnabledAsync();
        await Page.EvaluateAsync("""
            () => {
                // A browser extension or a fast keyboard user can focus the panel
                // before the server receives the render acknowledgement.
                const observer = new MutationObserver(() => {
                    const panel = document.querySelector('[role=dialog]');
                    if (!panel) return;
                    observer.disconnect();
                    panel.focus();
                    window.earlyFocus = panel === document.activeElement;
                });
                observer.observe(document.body, { subtree: true, childList: true });
            }
            """);
        await launch.PressAsync("Enter");
        var cancel = Page.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true });
        await Expect(cancel).ToBeFocusedAsync();
        Assert.True(await Page.EvaluateAsync<bool>("() => window.earlyFocus"));
        await cancel.PressAsync("Enter");
        await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
        await Expect(launch).ToBeFocusedAsync(new() { Timeout = 4000 });
    }

    [Fact]
    public async Task DismissingBeforeTheDialogModuleLoadsRestoresFocusAndLeavesScrollingUnlocked()
    {
        BeginBrowserGateTest();
        var import = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/Dialog/BzsDialog*.js*", async route =>
        {
            import.TrySetResult();
            await release.Task;
            await route.ContinueAsync();
        });
        try
        {
            await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.TaskNotifications, DemoDestinationUrls.English));
            var launch = Page.GetByRole(AriaRole.Button, new() { Name = "Prepare report", Exact = true });
            await Expect(launch).ToBeEnabledAsync();
            await launch.PressAsync("Enter");
            await import.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var cancel = Page.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true });
            await cancel.PressAsync("Enter");
            await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
            await Expect(launch).ToBeFocusedAsync(new() { Timeout = 3000 });
            release.TrySetResult();
            await launch.PressAsync("Enter");
            await Expect(cancel).ToBeFocusedAsync();
            await cancel.PressAsync("Escape");
            await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(0);
            await Expect(launch).ToBeFocusedAsync();
            Assert.False(await Page.EvaluateAsync<bool>("() => document.body.style.overflow === 'hidden'"));
            AssertNoUnexpectedBrowserErrors("early dismissal during interop import");
        }
        finally
        {
            release.TrySetResult();
            await Page.UnrouteAllAsync(new() { Behavior = UnrouteBehavior.Wait });
        }
    }

    [Fact]
    public async Task DeclinedRequestsReleaseFocusAndNeverStartWork()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.TaskNotifications, DemoDestinationUrls.English));
        var launch = Page.GetByRole(AriaRole.Button, new() { Name = "Prepare report", Exact = true });
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Create report?", Exact = true });
        var outcome = Page.GetByTestId("task-outcome");
        var cancel = dialog.GetByRole(AriaRole.Button, new() { Name = "Cancel", Exact = true });
        await Expect(launch).ToBeEnabledAsync();
        foreach (var path in new[] { "Cancelled", "Escape", "Close button" })
        {
            await launch.PressAsync("Enter");
            await Expect(dialog).ToBeVisibleAsync();
            await Expect(cancel).ToBeFocusedAsync();
            if (path == "Close button")
                await dialog.GetByRole(AriaRole.Button, new() { Name = "Close dialog" }).ClickAsync();
            else
                await cancel.PressAsync(path == "Escape" ? "Escape" : "Enter");
            await Expect(dialog).ToHaveCountAsync(0);
            await Expect(launch).ToBeFocusedAsync();
            await Expect(outcome).ToContainTextAsync(path);
            await Expect(Page.GetByTestId("task-attempts")).ToHaveTextAsync("0");
            Assert.False(await Page.EvaluateAsync<bool>("() => getComputedStyle(document.body).overflow === 'hidden'"));
        }
        AssertNoUnexpectedBrowserErrors("declining confirmation");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AcceptedRequestSurvivesFailureAndIsRecordedOnce(bool chinese)
    {
        BeginBrowserGateTest(chinese ? "zh-Hans" : "en-US");
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.TaskNotifications, chinese ? null : DemoDestinationUrls.English));
        var launch = Page.GetByRole(AriaRole.Button, new() { Name = chinese ? "准备报表" : "Prepare report", Exact = true });
        await Expect(launch).ToBeEnabledAsync();
        var name = Page.GetByRole(AriaRole.Textbox, new() { Name = chinese ? "报表名称" : "Report name" });
        await name.FillAsync("海风");
        await launch.PressAsync("Enter");
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await Expect(dialog).ToContainTextAsync("海风");
        var accept = dialog.GetByRole(AriaRole.Button, new() { Name = chinese ? "创建报表" : "Create report", Exact = true });
        await accept.PressAsync("Enter");
        await Expect(dialog).ToHaveCountAsync(0);
        var status = Page.GetByTestId("task-progress");
        await Expect(status.Locator("[aria-busy=true]")).ToHaveCountAsync(1);
        await Expect(launch).ToBeFocusedAsync();
        await launch.PressAsync("Enter");
        await Expect(status.GetByRole(AriaRole.Alert)).ToContainTextAsync(chinese ? "连接中断" : "Connection lost");
        await Expect(Page.GetByTestId("task-attempts")).ToHaveTextAsync("1");
        var retry = status.GetByRole(AriaRole.Button, new() { Name = chinese ? "重试创建" : "Retry report" });
        await retry.PressAsync("Enter");
        await Expect(status.GetByRole(AriaRole.Status)).ToContainTextAsync(chinese ? "报表已就绪" : "Report ready");
        await Expect(name).ToHaveValueAsync("海风");
        await Expect(Page.GetByTestId("task-attempts")).ToHaveTextAsync("2");
        var history = Page.GetByRole(AriaRole.Button, new() { Name = chinese ? "目录通知历史" : "Catalog notification history" });
        await Expect(history).ToHaveAccessibleNameAsync(chinese ? "目录通知历史 · 未读通知：1" : "Catalog notification history · Unread notifications: 1");
        await history.PressAsync("Enter");
        await Expect(dialog.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(1);
        await dialog.GetByRole(AriaRole.Button, new() { Name = chinese ? "标为已读：海风" : "Mark as read: 海风" }).PressAsync("Enter");
        await Expect(dialog.GetByRole(AriaRole.Status)).ToHaveTextAsync(chinese ? "未读通知：0" : "Unread notifications: 0");
        await dialog.GetByRole(AriaRole.Button, new() { Name = chinese ? "移除：海风" : "Dismiss: 海风" }).PressAsync("Enter");
        await Expect(dialog.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(0);
        await Expect(dialog).ToContainTextAsync(chinese ? "暂无通知" : "No notifications");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(history).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("confirmation and history");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StandaloneReportHistoryTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task CatalogHistoryIdentifiesReportAndLandingNotificationsAfterInAppNavigation()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));
        await Page.GetByTestId("landing-show-toast").ClickAsync();
        var landingToast = Page.GetByRole(AriaRole.Status, new() { Name = "Sample toast" });
        await Expect(landingToast).ToContainTextAsync("Saved");
        await landingToast.GetByRole(AriaRole.Button).ClickAsync();
        await Page.EvaluateAsync("() => { window.reportHistoryJourney = true; }");

        var catalog = Page.GetByRole(AriaRole.Navigation, new() { Name = "Bzs.Blazor catalog", Exact = true });
        await catalog.GetByRole(AriaRole.Link, new() { Name = "Task notifications", Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(server.Urls.To(DemoCatalogDestinations.TaskNotifications, DemoDestinationUrls.English));
        Assert.True(await Page.EvaluateAsync<bool>("() => window.reportHistoryJourney === true"));

        var history = Page.GetByRole(AriaRole.Button, new() { Name = "Catalog notification history · Unread notifications: 1", Exact = true });
        await Expect(history).ToBeEnabledAsync();
        await history.PressAsync("Enter");
        var historyDialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Catalog notification history", Exact = true });
        var entries = historyDialog.GetByRole(AriaRole.Listitem);
        var saved = entries.Filter(new() { Has = Page.GetByRole(AriaRole.Button, new() { Name = "Mark as read: Saved", Exact = true }) });
        await Expect(entries).ToHaveCountAsync(1);
        await Expect(saved).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(historyDialog).ToHaveCountAsync(0);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Prepare report", Exact = true }).PressAsync("Enter");
        var confirmation = Page.GetByRole(AriaRole.Dialog, new() { Name = "Create report?", Exact = true });
        await confirmation.GetByRole(AriaRole.Button, new() { Name = "Create report", Exact = true }).PressAsync("Enter");
        var status = Page.GetByTestId("task-progress");
        await Expect(status.GetByRole(AriaRole.Alert)).ToContainTextAsync("Connection lost");
        await status.GetByRole(AriaRole.Button, new() { Name = "Retry report", Exact = true }).PressAsync("Enter");
        await Expect(status.GetByRole(AriaRole.Status)).ToContainTextAsync("Report ready");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Catalog notification history · Unread notifications: 2", Exact = true })
            .PressAsync("Enter");
        await Expect(entries).ToHaveCountAsync(2);
        await Expect(saved).ToBeVisibleAsync();
        var report = entries.Filter(new() { Has = Page.GetByRole(AriaRole.Button, new() { Name = "Dismiss: Orion", Exact = true }) });
        await Expect(report).ToContainTextAsync("Report ready");
        await report.GetByRole(AriaRole.Button, new() { Name = "Mark as read: Orion", Exact = true }).PressAsync("Enter");
        await Expect(historyDialog.GetByRole(AriaRole.Status)).ToHaveTextAsync("Unread notifications: 1");
        await Expect(saved.GetByRole(AriaRole.Button, new() { Name = "Mark as read: Saved", Exact = true })).ToBeEnabledAsync();
        await report.GetByRole(AriaRole.Button, new() { Name = "Dismiss: Orion", Exact = true }).PressAsync("Enter");
        await Expect(report).ToHaveCountAsync(0);
        await Expect(entries).ToHaveCountAsync(1);
        await Expect(saved).ToBeVisibleAsync();
        await Expect(historyDialog.GetByRole(AriaRole.Status)).ToHaveTextAsync("Unread notifications: 1");
        AssertNoUnexpectedBrowserErrors("report and landing notifications");
    }
}
