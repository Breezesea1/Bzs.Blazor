using System.Text.RegularExpressions;
using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StatusPackBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task SharedAvatarSizesFollowDensityAndKeepTheFailedImageFallbackInPlace()
    {
        BeginBrowserGateTest();
        var example = await OpenSectionAsync("Identity and status");
        var scale = example.GetByRole(AriaRole.Group, new() { Name = "Avatar sizes" });
        var expectedNames = new[] { "Extra small", "Small", "Medium", "Large", "Extra large" };
        await AssertScaleAsync(scale, expectedNames, [24, 30, 36, 42, 48]);

        await example.GetByLabel("Status density").SelectOptionAsync("Comfortable");
        await Expect(scale.GetByRole(AriaRole.Img, new() { Name = "Medium", Exact = true })).ToHaveCSSAsync("height", "44px");
        await AssertScaleAsync(scale, expectedNames, [32, 38, 44, 50, 56]);

        var replacement = example.GetByTestId("status-pack-avatar-replacement");
        var before = (await replacement.BoundingBoxAsync())!;
        await example.GetByRole(AriaRole.Button, new() { Name = "Show reviewer" }).PressAsync("Enter");
        var reviewer = example.GetByRole(AriaRole.Img, new() { Name = "Release reviewer" });
        await Expect(reviewer).ToBeVisibleAsync();
        await Expect(reviewer.Locator("img")).ToHaveCountAsync(0);
        await Expect(reviewer.GetByText("AL", new() { Exact = true })).ToBeVisibleAsync();
        var after = (await replacement.BoundingBoxAsync())!;
        Assert.Equal((before.Width, before.Height), (after.Width, after.Height));

        await Page.SetViewportSizeAsync(680, 900);
        await Page.EvaluateAsync("() => document.documentElement.style.fontSize = '200%'");
        foreach (var (mode, material) in new[] { ("Light", "Glass"), ("Dark", "Glass"), ("Dark", "Solid") })
        {
            await example.GetByLabel("Status color scheme").SelectOptionAsync(mode);
            await example.GetByLabel("Status material").SelectOptionAsync(material);
            var badge = example.GetByText("Approval completed", new() { Exact = true });
            await Expect(badge).ToBeVisibleAsync();
            await Expect(badge).ToHaveCSSAsync("color-scheme", mode.ToLowerInvariant());
            await Expect(example.GetByText("Verified publication channel")).ToBeVisibleAsync();
            await Expect(example.GetByRole(AriaRole.Heading, new() { Name = "No items awaiting review" })).ToBeVisibleAsync();
            var foreground = await badge.EvaluateAsync<double[]>(
                "el => getComputedStyle(el).color.match(/[\\d.]+/g).slice(0, 3).map(Number)");
            // Sample the line's top leading. A translucent fill alone omits the actual backdrop.
            var screenshot = PngScreenshot.Load(await badge.ScreenshotAsync());
            var background = screenshot[screenshot.Width / 2, 2];
            var contrast = Contrast(Luminance(foreground[0], foreground[1], foreground[2]),
                Luminance(background.R, background.G, background.B));
            Assert.True(contrast >= 4.5, $"{mode}/{material} badge contrast was {contrast:F2}:1.");
            Assert.False(await example.EvaluateAsync<bool>("section => section.scrollWidth > section.clientWidth + 1"));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProgressReportsAvailabilityAndValuesWithoutMovingTheAction(bool reduce)
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = reduce ? ReducedMotion.Reduce : ReducedMotion.NoPreference });
        await OpenFeedbackAsync();
        var example = Page.GetByRole(AriaRole.Group, new() { Name = "Publishing progress example" });
        var progress = example.GetByRole(AriaRole.Progressbar, new() { Name = "Publishing progress" });
        var next = example.GetByRole(AriaRole.Button, new() { Name = "Advance publishing progress" });
        await Expect(progress).ToHaveAttributeAsync("aria-valuenow", "0");
        var before = await LayoutPositionAsync(next);

        await next.PressAsync("Enter");
        await Expect(progress).ToHaveAttributeAsync("aria-busy", "true");
        Assert.Null(await progress.GetAttributeAsync("aria-valuenow"));
        var animation = await progress.EvaluateAsync<string>(
            "el => getComputedStyle(el.parentElement, '::after').animationName");
        Assert.Equal(reduce, animation == "none");
        await AssertPositionAsync(next, before);

        await next.PressAsync("Enter");
        await Expect(progress).ToHaveAttributeAsync("aria-valuenow", "64");
        await Expect(progress).ToHaveAttributeAsync("aria-valuetext", "64%");
        await AssertPositionAsync(next, before);

        await next.PressAsync("Enter");
        await Expect(progress).ToHaveAttributeAsync("aria-valuetext", "100%");
        await AssertPositionAsync(next, before);
    }

    [Fact]
    public async Task ToastsUseTheirHostThemeAndExplicitLocalAppearance()
    {
        BeginBrowserGateTest();
        await OpenFeedbackAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = "Show persistent toast" }).PressAsync("Enter");
        var success = Page.GetByRole(AriaRole.Status, new() { Name = "Persistent toast" });
        await Expect(success).ToHaveCSSAsync("color-scheme", "light");
        await Expect(success).ToHaveAttributeAsync("aria-live", "polite");
        await Expect(success).ToHaveCSSAsync("backdrop-filter", new Regex("blur"));
        await AssertToastContrastAsync(success);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Show error toast" }).PressAsync("Enter");
        var error = Page.GetByRole(AriaRole.Alert, new() { Name = "Save failure toast" });
        await Expect(error).ToHaveCSSAsync("color-scheme", "dark");
        await Expect(error).ToHaveAttributeAsync("aria-live", "assertive");
        await Expect(error).ToHaveCSSAsync("backdrop-filter", "none");
        await AssertToastContrastAsync(error);
        Assert.NotEqual(await success.EvaluateAsync<string>("el => getComputedStyle(el).backgroundColor"),
            await error.EvaluateAsync<string>("el => getComputedStyle(el).backgroundColor"));
        Assert.Equal("2.75rem", await error.EvaluateAsync<string>(
            "el => getComputedStyle(el).getPropertyValue('--bzs-control-height').trim()"));
    }

    [Fact]
    public async Task EscapeCanCloseNotificationHistoryWhileTheDialogModuleIsStillLoading()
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
            var entry = ReferenceDirectory.Find("notification-center")!;
            await Page.GotoAsync(server.Urls.To(entry.Destination, DemoDestinationUrls.English));
            var preview = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
            var trigger = preview.GetByRole(AriaRole.Button, new() { Name = "Sync history" });
            var dialog = preview.GetByRole(AriaRole.Dialog, new() { Name = "Sync history" });
            await Expect(trigger).ToBeEnabledAsync();
            await trigger.PressAsync("Enter");
            await import.Task.WaitAsync(TimeSpan.FromSeconds(8));
            await Expect(dialog).ToBeVisibleAsync();
            await Expect(trigger).ToBeFocusedAsync();
            await Page.Keyboard.PressAsync("Escape");
            await Expect(dialog).ToHaveCountAsync(0, new() { Timeout = 5000 });
            await Expect(trigger).ToBeFocusedAsync();
            await Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");

            release.TrySetResult();
            await trigger.PressAsync("Enter");
            await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Close dialog" })).ToBeFocusedAsync();
            await Page.Keyboard.PressAsync("Escape");
            await Expect(dialog).ToHaveCountAsync(0);
            await Expect(trigger).ToBeFocusedAsync();
            AssertNoUnexpectedBrowserErrors("Early and active notification history dismissal");
        }
        finally
        {
            release.TrySetResult();
        }
    }

    [Fact]
    public async Task NotificationHistoryFollowsExpiryReadAndDismissalWithKeyboardFocus()
    {
        BeginBrowserGateTest();
        await OpenFeedbackAsync();
        var trigger = Page.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Notification history") });
        await Page.GetByRole(AriaRole.Button, new() { Name = "Show timed toast" }).PressAsync("Enter");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Show error toast" }).PressAsync("Enter");
        var timedToast = Page.GetByRole(AriaRole.Status, new() { Name = "Timed toast" });
        var errorToast = Page.GetByRole(AriaRole.Alert, new() { Name = "Save failure toast" });
        await Expect(errorToast).ToBeVisibleAsync();

        await trigger.PressAsync("Enter");
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Notification history" });
        var summary = dialog.GetByRole(AriaRole.Status);
        await Expect(summary).ToHaveTextAsync("Unread notifications: 2");
        await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Close dialog" })).ToBeFocusedAsync();
        var rows = dialog.GetByRole(AriaRole.Listitem);
        await Expect(rows).ToHaveCountAsync(2);
        var information = rows.Filter(new() { HasTextString = "Information" });
        var error = rows.Filter(new() { HasTextString = "Error" });
        await Expect(information).ToHaveCountAsync(1);
        await Expect(error).ToHaveCountAsync(1);

        var read = information.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Mark as read:") });
        await read.PressAsync("Enter");
        await Expect(summary).ToHaveTextAsync("Unread notifications: 1");
        await Expect(information.GetByText("Read", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(read).ToBeFocusedAsync();

        await error.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Dismiss:") }).PressAsync("Enter");
        await Expect(summary).ToBeFocusedAsync();
        await Expect(summary).ToHaveTextAsync("Unread notifications: 0");
        await Expect(errorToast).ToHaveCountAsync(0);
        await Expect(timedToast).ToHaveCountAsync(0);
        await Expect(rows).ToHaveCountAsync(1);

        await information.GetByRole(AriaRole.Button, new() { NameRegex = new Regex("^Dismiss:") }).PressAsync("Enter");
        await Expect(dialog.GetByRole(AriaRole.Heading, new() { Name = "No notifications" })).ToBeVisibleAsync();
        await summary.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(errorToast).ToHaveCountAsync(0);
        await Expect(timedToast).ToHaveCountAsync(0);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Show persistent toast" }).PressAsync("Enter");
        await trigger.PressAsync("Enter");
        await Expect(summary).ToHaveTextAsync("Unread notifications: 1");
        await Expect(rows).ToHaveCountAsync(1);
        await Expect(rows.GetByText("Success", new() { Exact = true })).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TaskRetryKeepsTheEditedInputAndMakesTheResultActionReachable(bool reduce)
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = reduce ? ReducedMotion.Reduce : ReducedMotion.NoPreference });
        var example = await OpenSectionAsync("Publishing task");
        var start = example.GetByRole(AriaRole.Button, new() { Name = "Publish report" });
        var input = example.GetByRole(AriaRole.Textbox, new() { Name = "Report name" });
        var status = example.GetByRole(AriaRole.Status);
        await input.FillAsync("Release metrics");
        var before = await LayoutPositionAsync(start);
        await start.PressAsync("Enter");
        await Expect(status).ToContainTextAsync("Publishing the report");
        await Expect(example.Locator("[aria-busy=true]")).ToHaveCountAsync(1);
        var duration = await status.EvaluateAsync<string>(
            "el => getComputedStyle(el.parentElement.parentElement.querySelector('svg')).animationDuration");
        Assert.Equal(reduce ? "0s" : "0.9s", duration);
        await Expect(start).ToHaveAttributeAsync("aria-disabled", "true");
        await start.PressAsync("Enter");
        await Expect(example.GetByText("Attempts · 1", new() { Exact = true })).ToBeVisibleAsync();
        await AssertPositionAsync(start, before);

        var failure = example.GetByRole(AriaRole.Alert);
        await Expect(failure).ToContainTextAsync("The publishing service is temporarily unavailable.");
        await Expect(example.Locator("[aria-busy=true]")).ToHaveCountAsync(0);
        await Expect(input).ToHaveValueAsync("Release metrics");
        await Expect(start).Not.ToHaveAttributeAsync("aria-disabled", "true");
        var retry = example.GetByRole(AriaRole.Button, new() { Name = "Retry publishing" });
        await retry.PressAsync("Enter");
        await Expect(status).ToContainTextAsync("Publishing the report");
        await Expect(retry).ToHaveCountAsync(0);

        await Expect(status).ToContainTextAsync("Publication complete · Release metrics");
        Assert.True(await status.EvaluateAsync<bool>("el => el.parentElement.parentElement === document.activeElement"));
        await Expect(example.GetByText("Attempts · 2", new() { Exact = true })).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Tab");
        var view = example.GetByRole(AriaRole.Button, new() { Name = "View published report" });
        await Expect(view).ToBeFocusedAsync();
        await view.PressAsync("Enter");
        await Expect(example.GetByText("Report opened · Release metrics")).ToBeVisibleAsync();
    }

    private async Task OpenFeedbackAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Feedback, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
    }

    private async Task<ILocator> OpenSectionAsync(string name)
    {
        await OpenFeedbackAsync();
        return Page.GetByRole(AriaRole.Region, new() { Name = name, Exact = true });
    }

    private async Task AssertScaleAsync(ILocator group, string[] names, int[] pixels)
    {
        for (var index = 0; index < names.Length; index++)
        {
            var avatar = group.GetByRole(AriaRole.Img, new() { Name = names[index], Exact = true });
            await Expect(avatar).ToHaveCSSAsync("height", $"{pixels[index]}px");
            await Expect(avatar).ToHaveCSSAsync("width", $"{pixels[index]}px");
        }
    }

    private static Task<int[]> LayoutPositionAsync(ILocator target) =>
        target.EvaluateAsync<int[]>("el => [el.offsetLeft, el.offsetTop]");

    private static async Task AssertToastContrastAsync(ILocator toast)
    {
        var foreground = await toast.EvaluateAsync<double[]>(
            "el => getComputedStyle(el).color.match(/[\\d.]+/g).slice(0, 3).map(Number)");
        var icon = await toast.Locator("svg").First.EvaluateAsync<double[]>(
            "el => getComputedStyle(el).color.match(/[\\d.]+/g).slice(0, 3).map(Number)");
        var screenshot = PngScreenshot.Load(await toast.ScreenshotAsync());
        // The bottom padding is free of content and includes the actual composited backdrop.
        var sample = screenshot[screenshot.Width / 2, screenshot.Height - 5];
        var background = Luminance(sample.R, sample.G, sample.B);
        Assert.True(Contrast(Luminance(foreground[0], foreground[1], foreground[2]), background) >= 4.5);
        Assert.True(Contrast(Luminance(icon[0], icon[1], icon[2]), background) >= 3);
    }

    private static double Contrast(double first, double second) =>
        (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);

    private static double Luminance(double red, double green, double blue) =>
        0.2126 * Linearize(red) + 0.7152 * Linearize(green) + 0.0722 * Linearize(blue);

    private static double Linearize(double channel)
    {
        var value = channel / 255;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static async Task AssertPositionAsync(ILocator target, int[] original)
    {
        var current = await LayoutPositionAsync(target);
        Assert.InRange(Math.Abs(current[0] - original[0]), 0, 1);
        Assert.InRange(Math.Abs(current[1] - original[1]), 0, 1);
    }
}
