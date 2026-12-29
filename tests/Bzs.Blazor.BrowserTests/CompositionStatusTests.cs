using System.Collections.Concurrent;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class CompositionTests
{
    [CompositionFact]
    public async Task ActivityAndOutcomesExposeOneStatusWithOrWithoutMotion()
    {
        BeginBrowserGateTest();
        await OpenAsync("composition-status");
        var activity = Page.GetByRole(AriaRole.Region, new() { Name = "Activity" });
        var status = activity.GetByRole(AriaRole.Status);
        await Expect(status).ToHaveTextAsync("Preparing export");
        await WaitForMotionAsync(activity);

        await Button("Start loading").ClickAsync();
        await Expect(status).ToHaveTextAsync("Loading parts");
        await WaitForMotionAsync(activity);
        await Button("Show voice").ClickAsync();
        await Expect(status).ToHaveTextAsync("Voice activity detected");
        await using var liveRegion = (await status.ElementHandleAsync())!;
        var accessibleVoice = await status.AriaSnapshotAsync();
        var before = await status.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled });
        await Button("Send sample frame").ClickAsync();
        await Page.WaitForFunctionAsync("""
            () => {
                const status = document.querySelector('[aria-label="Activity"] [role="status"]');
                const bar = status.querySelector('svg rect');
                return bar?.height.baseVal.value > 10;
            }
            """, null, new() { Timeout = 4_000 });
        var after = await status.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled });
        Assert.NotEqual(before, after);
        Assert.Equal(accessibleVoice, await status.AriaSnapshotAsync());

        await Button("Finish successfully").ClickAsync();
        await Expect(status).ToHaveTextAsync("Export ready");
        var success = await status.ScreenshotAsync();
        Assert.True(await liveRegion.EvaluateAsync<bool>("status => status.isConnected"));
        await AssertActivitySettledAsync();

        await Button("Start loading").ClickAsync();
        await Expect(status).ToHaveTextAsync("Loading parts");
        await WaitForMotionAsync(activity);
        await Button("Report failure").ClickAsync();
        await Expect(status).ToHaveTextAsync("Export failed");
        Assert.NotEqual(success, await status.ScreenshotAsync());
        Assert.True(await liveRegion.EvaluateAsync<bool>("status => status.isConnected"));
        await AssertActivitySettledAsync();
        await Button("Retry export").PressAsync("Enter");
        await Expect(status).ToHaveTextAsync("Preparing export");

        await Button("Toggle motion").ClickAsync();
        await AssertActivitySettledAsync();
        await Expect(status).ToBeVisibleAsync();
        await Button("Toggle motion").ClickAsync();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Button("Start loading").ClickAsync();
        await Expect(status).ToHaveTextAsync("Loading parts");
        await AssertActivitySettledAsync();
        AssertNoUnexpectedBrowserErrors();
    }

    [CompositionFact]
    public async Task AllActivityModesHaveLocalizedStaticText()
    {
        BeginBrowserGateTest();
        var requests = new ConcurrentQueue<string>();
        Page.Request += (_, request) => requests.Enqueue(request.Url);
        await Page.GotoAsync(new Uri(BaseUri, "composition-status-static").AbsoluteUri);
        var statuses = Page.GetByRole(AriaRole.Status);
        await Expect(statuses).ToHaveTextAsync(new[] { "正在思考", "正在加载", "语音活动", "已完成", "操作失败" });
        Assert.DoesNotContain(requests, url => url.Contains("/_content/Bzs.Blazor.Effects/", StringComparison.Ordinal)
            && url.EndsWith(".js", StringComparison.Ordinal));
        AssertNoUnexpectedBrowserErrors();
    }

    private Task AssertActivitySettledAsync() => Page.WaitForFunctionAsync("""
        () => document.querySelector('[aria-label="Activity"]')?.getAnimations({ subtree: true }).length === 0
        """);
}
