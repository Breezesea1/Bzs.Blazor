using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using System.Text.RegularExpressions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class CatalogConsumptionTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LandingStaysInteractiveWhenLensCannotAttach(bool blockModule)
    {
        BeginBrowserGateTest(blockModule ? "blocked" : "missing-export");
        var moduleRequested = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync(new Regex(@"/LandingPage(?:\.[a-z0-9]+)?\.razor\.js(?:\?.*)?$"), async route =>
        {
            if (blockModule)
            {
                await route.AbortAsync();
            }
            else
            {
                await route.FulfillAsync(new() { ContentType = "text/javascript", Body = "export {};" });
            }

            moduleRequested.TrySetResult();
        });

        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));
        await moduleRequested.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var landing = Page.GetByTestId("landing-page");
        await Expect(landing).ToHaveAttributeAsync("data-interactive", "true");
        await Expect(landing.GetByRole(AriaRole.Slider)).ToBeDisabledAsync();
        await Expect(landing.GetByTestId("landing-lens")).ToBeVisibleAsync();

        var form = landing.GetByTestId("landing-demo-strip");
        var name = form.GetByRole(AriaRole.Textbox);
        await name.FillAsync("Orion");
        var notifications = form.GetByRole(AriaRole.Switch);
        await notifications.PressAsync("Space");
        await Expect(notifications).Not.ToBeCheckedAsync(new() { Timeout = 5000 });

        await form.GetByTestId("landing-open-dialog").ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await Expect(dialog).ToBeVisibleAsync(new() { Timeout = 5000 });
        await Page.GetByTestId("landing-dialog-close").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0, new() { Timeout = 5000 });
        await Expect(name).ToHaveValueAsync("Orion");
        await Expect(Page.Locator("#blazor-error-ui")).ToBeHiddenAsync();

        await landing.GetByRole(AriaRole.Link, new() { Name = "Material Lab", Exact = true }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Material Lab", Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Textbox, new() { Name = "Theme JSON", Exact = true })).ToBeVisibleAsync();
    }
}
