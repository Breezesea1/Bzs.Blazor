using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed class UpgradePackageTests : BrowserGatePageTest
{
    [UpgradeConsumerFact]
    public async Task MigratedReviewArchiveAcceptsOrDeclinesEachGridChangeIndependently()
    {
        BeginBrowserGateTest();
        var home = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        await Page.GotoAsync(new Uri(home, "upgrade").AbsoluteUri);
        var archive = Page.GetByRole(AriaRole.Button, new() { Name = "Archive draft" });
        var state = Page.GetByTestId("view-state");
        await Expect(archive).ToBeEnabledAsync();
        await Expect(state).ToHaveTextAsync("Page 1 · Selected 0");
        await Expect(Page.GetByText("Harbor", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Columnheader, new() { Name = "Legacy code" })).ToHaveCountAsync(0);
        await archive.PressAsync("Enter");
        await Expect(Page.GetByText("Draft archived", new() { Exact = true })).ToBeVisibleAsync();
        var next = Page.GetByRole(AriaRole.Button, new() { Name = "转到下一页", Exact = true });
        var first = Page.GetByRole(AriaRole.Checkbox, new() { Name = "选择第 1 行", Exact = true });
        if (Environment.GetEnvironmentVariable("BZS_UPGRADE_STAGE") == "legacy")
        {
            await Expect(Page.GetByRole(AriaRole.Columnheader, new() { Name = "Owner" })).ToBeVisibleAsync();
            await first.CheckAsync();
            await next.ClickAsync();
            await Expect(state).ToHaveTextAsync("Page 2 · Selected 1");
            AssertNoUnexpectedBrowserErrors("original 0.7.0 consumer");
            return;
        }

        await Expect(archive).ToHaveCSSAsync("color", "rgb(153, 28, 49)");
        await Expect(archive).ToBeFocusedAsync();
        await Expect(archive).ToHaveCSSAsync("outline-width", "2px");
        await AssertErrorOutlineAndFocusAsync(archive);
        await Expect(archive).ToHaveCSSAsync("min-height", "30px");
        await Expect(Page.Locator("[data-bzs-avatar-visual]")).ToHaveCSSAsync("height", "42px");
        var lead = Page.GetByRole(AriaRole.Columnheader, new() { Name = "Lead" });
        var report = Page.GetByRole(AriaRole.Columnheader, new() { Name = "Report" });
        await Expect(lead).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Columnheader, new() { Name = "Region" })).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("migration-result")).ToContainTextAsync("owner → lead");
        Assert.True((await lead.BoundingBoxAsync())!.X < (await report.BoundingBoxAsync())!.X);
        var change = Page.GetByTestId("view-event");
        var accept = Page.GetByRole(AriaRole.Checkbox, new() { Name = "Accept changes" });
        await accept.UncheckAsync();
        await first.ClickAsync();
        await Expect(change).ToHaveTextAsync("Declined selection");
        await Expect(first).Not.ToBeCheckedAsync();
        await next.ClickAsync();
        await Expect(change).ToHaveTextAsync("Declined query");
        await Expect(state).ToHaveTextAsync("Page 1 · Selected 0");
        var chooser = Page.GetByRole(AriaRole.Button, new() { Name = "列", Exact = true });
        var visibility = Page.Locator("[data-bzs-data-grid-chooser-option='lead']").GetByRole(AriaRole.Checkbox);
        await chooser.ClickAsync();
        await visibility.ClickAsync();
        await Expect(change).ToHaveTextAsync("Declined layout");
        await Expect(lead).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Escape");
        await accept.CheckAsync();
        await first.CheckAsync();
        await Expect(state).ToHaveTextAsync("Page 1 · Selected 1");
        await next.ClickAsync();
        await Expect(state).ToHaveTextAsync("Page 2 · Selected 1");
        await Expect(Page.GetByText("Channel", new() { Exact = true })).ToBeVisibleAsync();
        await chooser.ClickAsync();
        await visibility.ClickAsync();
        await Expect(change).ToHaveTextAsync("Accepted layout");
        await Expect(lead).ToHaveCountAsync(0);
        await Page.Keyboard.PressAsync("Escape");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Restore migrated columns" }).ClickAsync();
        await Expect(lead).ToBeVisibleAsync();
        await Expect(state).ToHaveTextAsync("Page 2 · Selected 1");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Read unknown version" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("Previous view kept");
        await Expect(lead).ToBeVisibleAsync();
        await Expect(state).ToHaveTextAsync("Page 2 · Selected 1");
        AssertNoUnexpectedBrowserErrors("migrated review archive");
    }

    private async Task AssertErrorOutlineAndFocusAsync(ILocator button)
    {
        // Check the visible strokes together. Focus shadows can hide a simulated
        // inset border even though the computed colour is still correct.
        var box = (await button.BoundingBoxAsync())!;
        const int margin = 7;
        var png = PngScreenshot.Load(await Page.ScreenshotAsync(new()
        {
            Scale = ScreenshotScale.Css,
            Animations = ScreenshotAnimations.Disabled,
            Clip = new()
            {
                X = box.X - margin, Y = box.Y - margin,
                Width = box.Width + 2 * margin, Height = box.Height + 2 * margin
            }
        }));
        CheckEdge(i => png[png.Width / 2, i]);
        CheckEdge(i => png[png.Width / 2, png.Height - 1 - i]);
        CheckEdge(i => png[i, png.Height / 2]);
        CheckEdge(i => png[png.Width - 1 - i, png.Height / 2]);

        static void CheckEdge(Func<int, ScreenshotPixel> sample)
        {
            // Moving inwards across each straight side, expect the two-pixel
            // focus ring, a gap and the one-pixel semantic error outline.
            var band = Enumerable.Range(0, margin + 3).Select(i => sample(i) switch
            {
                { R: 72, G: 52, B: 205 } => 'F',
                { R: 191, G: 65, B: 84 } => 'E',
                _ => '.'
            });
            Assert.Equal("FF..E", string.Concat(band).Trim('.'));
        }
    }

    private sealed class UpgradeConsumerFactAttribute : FactAttribute
    {
        public UpgradeConsumerFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "core")
                Skip = "Requires the package-only review archive consumer.";
        }
    }
}
