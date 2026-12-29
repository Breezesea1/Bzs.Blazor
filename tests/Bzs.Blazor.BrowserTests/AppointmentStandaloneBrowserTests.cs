using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class AppointmentStandaloneBrowserTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task TouchEntryAndLanguageSwitchWorkFromTheStandaloneBasePath()
    {
        BeginBrowserGateTest();
        var touch = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ViewportSize = new() { Width = 396, Height = 850 },
        });
        var destination = DemoCatalogDestinations.Appointment;
        await touch.GotoAsync(server.Urls.To(destination, DemoDestinationUrls.English));
        await AppointmentJourney.ExerciseFormAsync(touch, chinese: false, touch: true);
        await AppointmentJourney.VerifyRazorAsync(touch, chinese: false, touch: true);

        await touch.GetByRole(AriaRole.Radiogroup, new() { Name = "Catalog language" })
            .GetByText("中文", new() { Exact = true }).TapAsync();
        await Expect(touch).ToHaveURLAsync(server.Urls.To(destination, DemoDestinationUrls.Chinese));
        await Expect(touch.Locator("html")).ToHaveAttributeAsync("lang", "zh-Hans");
        await AppointmentJourney.ExerciseFormAsync(touch, chinese: true, touch: true);
        await AppointmentJourney.VerifyRazorAsync(touch, chinese: true, touch: true);
        AssertNoUnexpectedBrowserErrors("standalone appointment touch entry and language switch");
    }
}
