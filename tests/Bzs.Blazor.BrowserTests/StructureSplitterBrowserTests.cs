using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureSplitterBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task PointerAndKeyboardShareConstraintsAndCancelledOrDeclinedResizesPreserveTheLayout()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1280, 900);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));
        await Page.Locator("#layout-drawer-close").ClickAsync();
        var demo = Page.GetByRole(AriaRole.Region, new() { Name = "Dispatch workbench" });
        var handle = demo.GetByRole(AriaRole.Separator, new() { Name = "Resize dispatch panes" });
        await handle.ScrollIntoViewIfNeededAsync();
        await Expect(handle).ToHaveAttributeAsync("aria-orientation", "vertical");
        await Expect(handle).ToHaveAttributeAsync("aria-valuemin", "25");
        await Expect(handle).ToHaveAttributeAsync("aria-valuemax", "75");
        await handle.FocusAsync();
        await handle.PressAsync("End");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "75");
        var keyboardBox = await handle.BoundingBoxAsync();
        Assert.NotNull(keyboardBox);

        await handle.PressAsync("Home");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "25");
        var minimumBox = await handle.BoundingBoxAsync();
        Assert.NotNull(minimumBox);
        await DragAsync(handle, keyboardBox.X - minimumBox.X + 24, cancel: false);
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "75");
        var pointerBox = await handle.BoundingBoxAsync();
        Assert.NotNull(pointerBox);
        Assert.InRange(Math.Abs(keyboardBox.X - pointerBox.X), 0, 1);

        await DragAsync(handle, -80, cancel: true);
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "75");
        var cancelledBox = await handle.BoundingBoxAsync();
        Assert.NotNull(cancelledBox);
        Assert.InRange(Math.Abs(pointerBox.X - cancelledBox.X), 0, 1);

        await demo.GetByRole(AriaRole.Button, new() { Name = "Keep accepted width" }).ClickAsync();
        await handle.PressAsync("Home");
        await Expect(demo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Unlock pane sizing to apply a new width");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "75");
        await demo.GetByRole(AriaRole.Button, new() { Name = "Keep accepted width" }).ClickAsync();
        await Page.SetViewportSizeAsync(390, 844);
        var direction = demo.GetByRole(AriaRole.Button, new() { Name = "Right-to-left panes" });
        await direction.ClickAsync();
        await Expect(direction).ToHaveAttributeAsync("aria-pressed", "true");
        await handle.PressAsync("ArrowRight");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "70");
        await demo.GetByRole(AriaRole.Button, new() { Name = "Review manifest" }).ClickAsync();
        await Expect(demo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Manifest reviewed");
        await Expect(demo.GetByRole(AriaRole.Heading, new() { Name = "Pickups" })).ToBeVisibleAsync();
        await Expect(demo.GetByRole(AriaRole.Heading, new() { Name = "Deliveries" })).ToBeVisibleAsync();
    }

    private async Task DragAsync(ILocator handle, float distance, bool cancel)
    {
        var bounds = await handle.BoundingBoxAsync();
        Assert.NotNull(bounds);
        var x = bounds.X + bounds.Width / 2;
        var y = bounds.Y + bounds.Height / 2;
        if (cancel)
        {
            await handle.EvaluateAsync("element => element.addEventListener('pointerdown', event => element.testPointerId = event.pointerId, { once: true })");
        }
        await Page.Mouse.MoveAsync(x, y);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(x + distance, y, new() { Steps = 6 });
        if (cancel)
        {
            await handle.EvaluateAsync("element => element.dispatchEvent(new PointerEvent('pointercancel', { pointerId: element.testPointerId }))");
        }
        await Page.Mouse.UpAsync();
    }
}
