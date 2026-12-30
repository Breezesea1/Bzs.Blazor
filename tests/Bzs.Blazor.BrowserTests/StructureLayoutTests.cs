using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureLayoutTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NarrowDrawerReturnsFocusToItsTriggerAfterKeyboardOrTouchDismissal(bool touch)
    {
        BeginBrowserGateTest(touch ? "touch" : "keyboard");
        var page = await NewObservedPageAsync(new()
        {
            HasTouch = touch,
            ViewportSize = new() { Width = 390, Height = 844 },
        });
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));
        var drawer = page.Locator("#layout-navigation-drawer");
        var close = page.Locator("#layout-drawer-close");
        await close.ClickAsync();
        var toggle = page.Locator("#layout-drawer-toggle");
        await Expect(toggle).ToHaveAttributeAsync("aria-expanded", "false");

        if (touch)
        {
            await toggle.TapAsync();
        }
        else
        {
            await toggle.FocusAsync();
            await toggle.PressAsync("Enter");
        }

        await Expect(close).ToBeFocusedAsync();
        if (touch)
        {
            await close.TapAsync();
        }
        else
        {
            await close.PressAsync("Escape");
        }

        await Expect(drawer).ToHaveAttributeAsync("aria-hidden", "true");
        await Expect(toggle).ToBeFocusedAsync(new() { Timeout = 5000 });
        AssertNoUnexpectedBrowserErrors("responsive shell focus return");
    }

    [Theory]
    [InlineData(1280, "1")]
    [InlineData(390, "1")]
    [InlineData(640, "2")]
    public async Task DensityAndDirectionKeepThePrimaryActionReachable(int width, string zoom)
    {
        BeginBrowserGateTest($"{width}-{zoom}");
        await Page.SetViewportSizeAsync(width, 900);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Layout, DemoDestinationUrls.English));
        await Page.Locator("#layout-drawer-close").ClickAsync();
        await Expect(Page.Locator("#layout-navigation-drawer")).ToHaveAttributeAsync("aria-hidden", "true");
        var controls = Page.GetByTestId("structure-shell-controls");
        await controls.EvaluateAsync("(element, zoom) => element.style.zoom = zoom", zoom);
        var density = controls.GetByRole(AriaRole.Button, new() { Name = "Comfortable spacing" });
        var direction = controls.GetByRole(AriaRole.Button, new() { Name = "Right-to-left" });
        var approve = controls.GetByRole(AriaRole.Button, new() { Name = "Approve review" });
        var compact = await approve.EvaluateAsync<int>("element => element.offsetHeight");

        await density.ClickAsync();
        await Expect(density).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.True(await approve.EvaluateAsync<int>("element => element.offsetHeight") > compact);
        await direction.ClickAsync();
        await Expect(controls).ToHaveAttributeAsync("dir", "rtl");
        await direction.FocusAsync();
        await direction.PressAsync("Tab");
        await Expect(approve).ToBeFocusedAsync();
        await approve.PressAsync("Enter");
        await Expect(controls.GetByRole(AriaRole.Status)).ToHaveTextAsync("Review approved");
        Assert.True(await controls.EvaluateAsync<bool>("element => element.scrollWidth <= element.clientWidth + 1"));
    }
}
