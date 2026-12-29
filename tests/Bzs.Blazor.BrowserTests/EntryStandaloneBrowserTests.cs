using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class EntryStandaloneBrowserTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task StandaloneWebAssemblyAppliesStructuredEditsAndReadsDroppedFiles()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();

        var batch = Page.GetByRole(AriaRole.Textbox, new() { Name = "Batch code", Exact = true });
        var pin = Page.GetByRole(AriaRole.Textbox, new() { Name = "Confirmation PIN", Exact = true });
        await batch.FillAsync("1024");
        await pin.FillAsync("0123");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Check codes", Exact = true }).ClickAsync();
        await Expect(batch).ToHaveValueAsync("10-24");
        await Expect(pin).ToHaveValueAsync("0123");
        await Expect(Page.GetByTestId("entry-structured-status")).ToHaveTextAsync("Checked batch 1024 and a 4-digit PIN.");

        var zone = Page.GetByRole(AriaRole.Group, new() { Name = "File drop zone" });
        await EntryFileBrowserTests.DropAsync(zone, "notes.txt");
        await Expect(Page.GetByTestId("entry-file-status")).ToHaveTextAsync("Selected notes.txt.");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Check attachments", Exact = true }).ClickAsync();
        await Expect(Page.GetByTestId("entry-file-status")).ToHaveTextAsync("Read 5 bytes from the accepted attachments.");
        AssertNoUnexpectedBrowserErrors("standalone structured and file drop entry");
    }
}
