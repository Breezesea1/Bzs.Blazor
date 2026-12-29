using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ChronosAdjustmentsBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task SlidersWorkWithKeysPointerAndTouchAndReportFormErrors()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new() { HasTouch = true, ReducedMotion = ReducedMotion.Reduce });
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        var form = page.GetByRole(AriaRole.Region, new() { Name = "Sliders and colour" });
        await Expect(page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var volume = form.GetByRole(AriaRole.Slider, new() { Name = "Volume", Exact = true });
        var lower = form.GetByRole(AriaRole.Slider, new() { Name = "Lower value", Exact = true });
        var upper = form.GetByRole(AriaRole.Slider, new() { Name = "Upper value", Exact = true });
        var submit = form.GetByRole(AriaRole.Button, new() { Name = "Save adjustments", Exact = true });
        var status = form.GetByTestId("chronos-adjustments-status");
        await Expect(form.GetByRole(AriaRole.Slider, new() { Name = "Fixed volume", Exact = true })).ToBeDisabledAsync();
        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("Correct the adjustments.");
        await Expect(upper).ToHaveAttributeAsync("aria-invalid", "true");

        await upper.PressAsync("ArrowLeft");
        await Expect(upper).ToHaveValueAsync("95");
        await Expect(upper).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await lower.PressAsync("ArrowRight");
        await Expect(status).ToHaveTextAsync("This lower value is reserved.");
        await Expect(lower).ToHaveValueAsync("20");
        await lower.PressAsync("ArrowLeft");
        await Expect(lower).ToHaveValueAsync("15");
        await volume.PressAsync("Home");
        await Expect(volume).ToHaveValueAsync("0");
        await volume.PressAsync("ArrowRight");
        await Expect(volume).ToHaveValueAsync("5");

        await volume.ScrollIntoViewIfNeededAsync();
        var bounds = await volume.BoundingBoxAsync();
        Assert.NotNull(bounds);
        await page.Mouse.MoveAsync(bounds.X + 20, bounds.Y + bounds.Height / 2);
        await page.Mouse.DownAsync();
        await page.Mouse.MoveAsync(bounds.X + bounds.Width - 8, bounds.Y + bounds.Height / 2, new() { Steps = 5 });
        await page.Mouse.UpAsync();
        await Expect(volume).ToHaveValueAsync("100");
        await volume.TapAsync(new() { Position = new() { X = 8, Y = bounds.Height / 2 } });
        await Expect(volume).ToHaveValueAsync("0");
        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("0 · 15–95 · #1020AF");
        AssertNoUnexpectedBrowserErrors("slider form");
    }

    [Fact]
    public async Task ScopedPickerCommitsAccessiblePreviewOnceAndRestoresFocusOnApplyAndEscape()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var form = Page.GetByRole(AriaRole.Region, new() { Name = "Sliders and colour" });
        var trigger = form.GetByRole(AriaRole.Button, new() { Name = "Brand colour", Exact = true });
        var panel = form.GetByRole(AriaRole.Dialog, new() { Name = "Choose a colour", Exact = true });
        var changes = form.GetByTestId("chronos-color-count");
        await trigger.PressAsync("Enter");
        await Expect(panel).ToHaveCSSAsync("color-scheme", "dark");
        var blue = panel.GetByRole(AriaRole.Button, new() { Name = "Blue", Exact = true });
        await blue.PressAsync("Enter");
        await Expect(blue).ToHaveAttributeAsync("aria-pressed", "true");
        var hex = panel.GetByRole(AriaRole.Textbox, new() { Name = "Hexadecimal colour", Exact = true });
        await Expect(hex).ToHaveValueAsync("#2864C8");
        var red = panel.GetByRole(AriaRole.Slider, new() { Name = "Red", Exact = true });
        await red.PressAsync("ArrowRight");
        await Expect(red).ToHaveValueAsync("41");
        await Expect(hex).ToHaveValueAsync("#2964C8");
        var preview = panel.GetByRole(AriaRole.Img, new() { Name = "Preview #2964C8", Exact = true });
        await Expect(preview.Locator("rect")).ToHaveAttributeAsync("fill", "#2964C8");
        await Expect(changes).ToHaveTextAsync("Colour changes 0");
        await panel.GetByRole(AriaRole.Button, new() { Name = "Apply colour", Exact = true }).PressAsync("Enter");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToHaveTextAsync("#2964C8");
        await Expect(changes).ToHaveTextAsync("Colour changes 1");

        await form.GetByRole(AriaRole.Button, new() { Name = "Use light picker", Exact = true }).ClickAsync();
        await trigger.PressAsync("Enter");
        await Expect(panel).ToHaveCSSAsync("color-scheme", "light");
        await blue.PressAsync("Enter");
        await Expect(blue).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(blue).ToBeFocusedAsync();
        await hex.FillAsync("red; background: url(test)");
        await Expect(hex).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(panel.GetByRole(AriaRole.Img)).ToHaveCountAsync(0);
        await Expect(panel.GetByRole(AriaRole.Button, new() { Name = "Apply colour", Exact = true })).ToBeDisabledAsync();
        await hex.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
        await Expect(trigger).ToHaveTextAsync("#2964C8");
        await Expect(trigger).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(changes).ToHaveTextAsync("Colour changes 1");
        AssertNoUnexpectedBrowserErrors("scoped colour picker");
    }
}
