using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureCarouselBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task CarouselKeepsOrientationAndFocusThroughTouchKeyboardAndItemRemoval()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ReducedMotion = ReducedMotion.Reduce,
            ViewportSize = new() { Width = 640, Height = 880 },
        });
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));
        await page.Locator("#layout-drawer-close").ClickAsync();
        var carousel = page.GetByRole(AriaRole.Region, new() { Name = "Dispatch route gallery" });
        var next = carousel.GetByRole(AriaRole.Button, new() { Name = "Next item" });
        var previous = carousel.GetByRole(AriaRole.Button, new() { Name = "Previous item" });
        var position = carousel.GetByRole(AriaRole.Status);
        var media = carousel.GetByTestId("structure-route-media");
        await Expect(position).ToHaveTextAsync("Riverside depot, 1 of 3");

        await next.TapAsync();
        await Expect(position).ToHaveTextAsync("East hub, 2 of 3");
        await previous.PressAsync("ArrowLeft");
        await Expect(position).ToHaveTextAsync("Riverside depot, 1 of 3");

        await SwipeLeftAsync(page, media);
        await Expect(position).ToHaveTextAsync("East hub, 2 of 3");
        var direction = page.GetByRole(AriaRole.Button, new() { Name = "Right-to-left previews" });
        await direction.PressAsync("Enter");
        await Expect(direction).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(carousel).ToHaveAttributeAsync("dir", "rtl");
        await page.SetViewportSizeAsync(390, 844);
        await next.PressAsync("ArrowLeft");
        await Expect(position).ToHaveTextAsync("North receiving dock, 3 of 3");
        var bounds = await media.BoundingBoxAsync();
        Assert.NotNull(bounds);
        Assert.InRange(bounds.Width / bounds.Height, 1.75f, 1.8f);

        var remove = carousel.GetByRole(AriaRole.Button, new() { Name = "Remove preview" });
        await remove.FocusAsync();
        await remove.PressAsync("Enter");
        await Expect(position).ToHaveTextAsync("Riverside depot, 1 of 2");
        await Expect(carousel).ToBeFocusedAsync();
        await remove.ClickAsync();
        await Expect(position).ToHaveTextAsync("East hub, 1 of 1");
        await Expect(next).ToHaveAttributeAsync("aria-disabled", "true");
        await remove.ClickAsync();
        await Expect(position).ToHaveTextAsync("No items");
        await Expect(previous).ToHaveAttributeAsync("aria-disabled", "true");
    }

    private static async Task SwipeLeftAsync(IPage page, ILocator media)
    {
        await media.ScrollIntoViewIfNeededAsync();
        if (page.Context.Browser!.BrowserType.Name == "chromium")
        {
            var bounds = await media.BoundingBoxAsync();
            Assert.NotNull(bounds);
            var x = bounds.X + bounds.Width * .75;
            var y = bounds.Y + bounds.Height * .5;
            await StructureTouch.SwipeAsync(page, x, y, x - bounds.Width * .5, y);
        }
        else
        {
            await media.DispatchEventAsync("pointerdown", new { pointerType = "touch", pointerId = 1, isPrimary = true, clientX = 210, clientY = 60 });
            await media.DispatchEventAsync("pointerup", new { pointerType = "touch", pointerId = 1, isPrimary = true, clientX = 70, clientY = 60 });
        }
    }
}
