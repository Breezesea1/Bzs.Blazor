using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureSurfaceBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task BriefingPreservesMediaRatioNestedGeometryAndKeyboardScrollAccess()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1280, 900);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));
        await Page.Locator("#layout-drawer-close").ClickAsync();
        await Expect(Page.Locator("#layout-navigation-drawer")).ToHaveAttributeAsync("aria-hidden", "true");
        var demo = Page.GetByRole(AriaRole.Region, new() { Name = "Delivery briefing" });
        var panel = Page.GetByTestId("structure-briefing-panel");
        var card = Page.GetByTestId("structure-briefing-card");
        var media = Page.GetByTestId("structure-briefing-media");
        var light = await card.EvaluateAsync<string>("element => getComputedStyle(element).backgroundColor");
        var panelRadius = await panel.EvaluateAsync<double>("element => parseFloat(getComputedStyle(element).borderStartStartRadius)");
        var panelInset = await panel.EvaluateAsync<double>("element => parseFloat(getComputedStyle(element).paddingInlineStart)");
        Assert.Equal(panelRadius - panelInset,
            await card.EvaluateAsync<double>("element => parseFloat(getComputedStyle(element).borderStartStartRadius)"));
        await Expect(card).Not.ToHaveCSSAsync("box-shadow", "none");
        await AssertRatioAsync(media);

        await demo.GetByRole(AriaRole.Button, new() { Name = "Dark briefing" }).ClickAsync();
        await Expect(card).Not.ToHaveCSSAsync("background-color", light);
        await Page.SetViewportSizeAsync(390, 844);
        await demo.EvaluateAsync("element => element.style.fontSize = '200%'");
        await AssertRatioAsync(media);
        await demo.GetByRole(AriaRole.Button, new() { Name = "Confirm handover" }).ClickAsync();
        await Expect(demo.GetByText("Handover confirmed")).ToBeVisibleAsync();

        var scroll = demo.GetByRole(AriaRole.Region, new() { Name = "Dispatch checkpoints" });
        var review = scroll.GetByRole(AriaRole.Button, new() { Name = "Record log review" });
        await scroll.FocusAsync();
        await scroll.PressAsync("Tab");
        await Expect(review).ToBeFocusedAsync();
        Assert.True(await scroll.EvaluateAsync<bool>("element => element.scrollTop > 0"));
        await review.PressAsync("Enter");
        await Expect(scroll.GetByRole(AriaRole.Status)).ToHaveTextAsync("Log review recorded");
        await review.PressAsync("Tab");
        var afterScroll = demo.GetByRole(AriaRole.Link, new() { Name = "Back to briefing heading" });
        var afterBriefing = Page.GetByRole(AriaRole.Button, new() { Name = "Right-to-left panes" });
        await Expect(afterScroll.Or(afterBriefing).And(Page.Locator(":focus"))).ToHaveCountAsync(1);
    }

    private static async Task AssertRatioAsync(ILocator media)
    {
        var bounds = await media.BoundingBoxAsync();
        Assert.NotNull(bounds);
        Assert.InRange(bounds.Width / bounds.Height, 1.75f, 1.8f);
    }

    [Fact]
    public async Task TouchCanReviewTheOffscreenDispatchLog()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ViewportSize = new() { Width = 390, Height = 844 },
        });
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));
        await page.Locator("#layout-drawer-close").TapAsync();
        var scroll = page.GetByRole(AriaRole.Region, new() { Name = "Dispatch checkpoints" });
        var review = scroll.GetByRole(AriaRole.Button, new() { Name = "Record log review" });
        if (page.Context.Browser!.BrowserType.Name == "chromium")
        {
            await scroll.ScrollIntoViewIfNeededAsync();
            var bounds = await scroll.BoundingBoxAsync();
            Assert.NotNull(bounds);
            var x = bounds.X + bounds.Width * .5;
            await StructureTouch.SwipeAsync(page, x, bounds.Y + bounds.Height * .85, x, bounds.Y + bounds.Height * .15);
            await Expect(review).ToBeInViewportAsync();
            Assert.True(await scroll.EvaluateAsync<bool>("element => element.scrollTop > 0"));
        }
        await review.TapAsync();
        await Expect(scroll.GetByRole(AriaRole.Status)).ToHaveTextAsync("Log review recorded");
    }
}
