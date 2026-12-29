using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class BatchDetailsStandaloneBrowserTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task StandalonePreservesTheBasePathAndSupportsBothLanguages()
    {
        BeginBrowserGateTest();
        var destination = DemoCatalogDestinations.BatchDetails;
        await Page.GotoAsync(server.Urls.To(destination, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Groups and batch corrections", Level = 1 })).ToBeVisibleAsync();
        await BatchDetailsJourney.InspectAsync(Page, chinese: false);

        await Page.GetByRole(AriaRole.Radiogroup, new() { Name = "Catalog language" })
            .GetByText("中文", new() { Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(server.Urls.To(destination, DemoDestinationUrls.Chinese));
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", "zh-Hans");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "分组与批量修正", Level = 1 })).ToBeVisibleAsync();
        await BatchDetailsJourney.InspectAsync(Page, chinese: true);
        await BatchDetailsJourney.CopyAverageExampleAsync(Page, chinese: true);
        await BatchDetailsJourney.CorrectAsync(Page, chinese: true, average: true);
        AssertNoUnexpectedBrowserErrors("Standalone batch details");
    }
}
