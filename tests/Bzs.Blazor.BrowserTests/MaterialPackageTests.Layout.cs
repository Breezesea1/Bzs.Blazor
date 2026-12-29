using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class MaterialPackageTests
{
    [LayoutConsumerFact]
    public async Task AModalCoversAdjacentCardsEvenBeforeTheDialogModuleLoads()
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
            var history = await OpenLayoutAsync();
            var action = Page.GetByRole(AriaRole.Button, new() { Name = "Approve" });
            var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "History" });
            var bounds = (await action.BoundingBoxAsync())!;
            await history.PressAsync("Enter");
            await import.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await Expect(dialog).ToBeVisibleAsync();
            var x = bounds.X + bounds.Width / 2;
            var y = bounds.Y + bounds.Height / 2;
            Assert.False(await action.EvaluateAsync<bool>(
                """
                el => {
                    const { x, y, width, height } = el.getBoundingClientRect();
                    return el.contains(document.elementFromPoint(x + width / 2, y + height / 2));
                }
                """));
            await Page.Mouse.ClickAsync(x, y);
            await Expect(dialog).ToHaveCountAsync(0);
            await Expect(Page.GetByText("Approvals 0")).ToBeVisibleAsync();
            release.TrySetResult();
            await history.PressAsync("Enter");
            await Expect(dialog.GetByRole(AriaRole.Button).First).ToBeFocusedAsync();
            await Page.Keyboard.PressAsync("Escape");
            await Expect(history).ToBeFocusedAsync();
            await WaitForCardAsync("Activity");
            await action.ClickAsync();
            await Expect(Page.GetByText("Approvals 1")).ToBeVisibleAsync();
            AssertNoUnexpectedBrowserErrors("Modal over adjacent optical cards");
        }
        finally
        {
            release.TrySetResult();
        }
    }

    [LayoutConsumerFact]
    public async Task AnOverlayHostInsideACardKeepsNotificationsAtTheViewportEdge()
    {
        BeginBrowserGateTest();
        await OpenLayoutAsync();
        var card = Page.GetByRole(AriaRole.Article, new() { Name = "Updates" });
        var toast = Page.GetByRole(AriaRole.Status, new() { Name = "Review update" });
        await Expect(card).Not.ToHaveCSSAsync("backdrop-filter", "none");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Notify" }).ClickAsync();
        await Expect(toast).ToBeVisibleAsync();
        await CheckEdgeAsync();
        await Page.EvaluateAsync("() => window.scrollTo(0, 315)");
        await Page.WaitForFunctionAsync("() => window.scrollY >= 300");
        await CheckEdgeAsync();
        await ChangeMaterialAsync(true);
        await CheckEdgeAsync();
        await ChangeMaterialAsync(false);
        await CheckEdgeAsync();
        await toast.GetByRole(AriaRole.Button).ClickAsync();
        await Expect(toast).ToHaveCountAsync(0);
        await Expect(card).Not.ToHaveCSSAsync("backdrop-filter", "none");
        AssertNoUnexpectedBrowserErrors("Fixed toast from inside a glass card");

        async Task CheckEdgeAsync()
        {
            var rect = (await toast.BoundingBoxAsync())!;
            var width = await Page.EvaluateAsync<int>("document.documentElement.clientWidth");
            Assert.InRange(rect.Y, 15, 17);
            Assert.InRange(width - rect.X - rect.Width, 15, 17);
        }
    }

    [LayoutConsumerFact]
    public async Task ACardCanBecomeStickyAndReturnToFlowWhileTheSceneIsActive()
    {
        BeginBrowserGateTest();
        await OpenLayoutAsync();
        var notes = Page.GetByRole(AriaRole.Region, new() { Name = "Notes" });
        var summary = await WaitForCardAsync("Summary");
        var pin = Page.GetByRole(AriaRole.Button, new() { Name = "Pin" });
        await pin.ClickAsync();
        await Expect(pin).ToHaveAttributeAsync("aria-pressed", "true");
        await notes.EvaluateAsync("el => el.scrollTop = 112");
        await Expect(summary).ToHaveCSSAsync("position", "sticky");
        await CheckTopAsync(0);
        await ChangeMaterialAsync(true);
        await CheckTopAsync(0);
        await ChangeMaterialAsync(false);
        await WaitForCardAsync("Summary");
        await CheckTopAsync(0);
        await pin.ClickAsync();
        await Expect(pin).ToHaveAttributeAsync("aria-pressed", "false");
        await CheckTopAsync(-112);
        await notes.EvaluateAsync("el => el.scrollTop = 0");
        await CheckTopAsync(0);
        AssertNoUnexpectedBrowserErrors("Sticky and in-flow glass cards");

        async Task CheckTopAsync(int offset)
        {
            var top = (await notes.BoundingBoxAsync())!.Y;
            Assert.InRange((await summary.BoundingBoxAsync())!.Y - top, offset - 1, offset + 1);
        }
    }

    [LayoutConsumerFact]
    public async Task AnAbsolutelyPositionedTagEntryKeepsItsOriginAndDraftOnFocus()
    {
        BeginBrowserGateTest();
        await OpenLayoutAsync();
        var entry = Page.GetByLabel("Topics", new() { Exact = true });
        var start = (await entry.BoundingBoxAsync())!;
        await entry.FillAsync("Pending");
        await Expect(entry).ToBeFocusedAsync();
        await CheckEntryAsync();
        await entry.PressAsync("Tab");
        await Expect(entry).Not.ToBeFocusedAsync();
        await CheckEntryAsync();
        await ChangeMaterialAsync(true);
        await CheckEntryAsync();
        await ChangeMaterialAsync(false);
        await WaitForCardAsync("Activity");
        await CheckEntryAsync();
        AssertNoUnexpectedBrowserErrors("Absolute tag input in an optical scene");

        async Task CheckEntryAsync()
        {
            await Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");
            await Expect(Page.GetByText("Planning", new() { Exact = true })).ToBeVisibleAsync();
            await Expect(entry).ToHaveValueAsync("Pending");
            var bounds = (await entry.BoundingBoxAsync())!;
            Assert.InRange(Math.Abs(start.X - bounds.X), 0, 1);
            Assert.InRange(Math.Abs(start.Y - bounds.Y), 0, 1);
        }
    }

    [MaterialConsumerTheory]
    [InlineData("From", false, "west")]
    [InlineData("To", true, "east")]
    public async Task ACustomWidthCascaderShowsItsIndicatorInsideTheNativeHitTarget(
        string label, bool rtl, string value)
    {
        BeginBrowserGateTest(label);
        await OpenLayoutAsync();
        var field = Page.GetByRole(AriaRole.Combobox, new() { Name = label, Exact = true });
        var png = PngScreenshot.Load(await field.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        // Look for the dark chevron against the light, otherwise empty end padding.
        var start = rtl ? 8 : png.Width - 32;
        var ink = (from x in Enumerable.Range(start, 24)
                   from y in Enumerable.Range(png.Height / 2 - 6, 12)
                   where png[x, y].R < 128
                   select x).ToArray();
        Assert.True(ink.Length >= 8 && ink.Max() - ink.Min() >= 6, $"Only {ink.Length} indicator pixels.");
        var bounds = (await field.BoundingBoxAsync())!;
        await Page.Mouse.ClickAsync(bounds.X + (ink.Min() + ink.Max()) / 2f, bounds.Y + bounds.Height / 2);
        await Page.Keyboard.PressAsync("Escape");
        await Expect(field).ToBeFocusedAsync();
        await field.PressAsync(rtl ? "ArrowUp" : "ArrowDown");
        await field.PressAsync("Enter");
        await Expect(field).ToHaveValueAsync(value);

        await Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        await Expect(field).ToHaveCSSAsync("appearance", "auto");
        await Expect(field).ToHaveCSSAsync("background-image", "none");
        await field.PressAsync(rtl ? "ArrowDown" : "ArrowUp");
        await field.PressAsync("Enter");
        await Expect(field).ToHaveValueAsync(rtl ? "west" : "east");
        AssertNoUnexpectedBrowserErrors("Cascader indicator and native selection");
    }

    private async Task<ILocator> OpenLayoutAsync()
    {
        await Page.SetViewportSizeAsync(1280, 960);
        var home = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        await Page.GotoAsync(new Uri(home, "optical-layout").AbsoluteUri);
        var history = Page.GetByRole(AriaRole.Button, new() { Name = "History" });
        await Expect(history).ToBeEnabledAsync();
        await WaitForCardAsync("Activity");
        await WaitForCardAsync("Decisions");
        return history;
    }

    private async Task<ILocator> WaitForCardAsync(string title)
    {
        var card = Page.GetByRole(AriaRole.Article, new() { Name = title });
        await Page.WaitForFunctionAsync("""
            card => [...card.querySelectorAll("canvas")].some(image =>
                image.width && image.height && image.getContext("2d").getImageData(8, 8, 1, 1).data[2] > 180)
            """, await card.ElementHandleAsync());
        return card;
    }

    private async Task ChangeMaterialAsync(bool solid)
    {
        var button = Page.GetByRole(AriaRole.Button, new() { Name = "Solid" });
        await button.EvaluateAsync("el => el.click()");
        await Expect(button).ToHaveAttributeAsync("aria-pressed", solid ? "true" : "false");
    }

    private sealed class LayoutConsumerFactAttribute : FactAttribute
    {
        public LayoutConsumerFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "core")
            {
                Skip = "Requires the installed core package and optical layout page.";
            }
        }
    }
}
