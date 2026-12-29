using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class StructureCommandBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task DockAndShortcutOpenOnePaletteAndReturnFocusAfterUseOrEscape()
    {
        BeginBrowserGateTest();
        var tabsUrl = server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English);
        await Page.GotoAsync(tabsUrl);
        await Expect(Page.GetByTestId("tabs-runtime-status")).ToHaveTextAsync("Interactive runtime ready");
        var demo = Page.GetByRole(AriaRole.Region, new() { Name = "Dispatch commands" });
        var notes = demo.GetByRole(AriaRole.Textbox, new() { Name = "Dispatch notes" });
        var launcher = demo.GetByRole(AriaRole.Button, new() { Name = "Find a dispatch command" });
        var refresh = demo.GetByRole(AriaRole.Button, new() { Name = "Refresh dispatches" });
        var palette = demo.Locator("[data-bzs-command-palette]");
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Command palette" });
        var search = dialog.GetByRole(AriaRole.Combobox, new() { Name = "Search commands" });

        await Expect(palette).ToHaveAttributeAsync("data-bzs-command-ready", "true");
        await notes.FillAsync("Review gate 4");
        await notes.PressAsync("Control+k");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(notes).ToHaveValueAsync("Review gate 4");

        await Expect(launcher).ToHaveAttributeAsync("aria-controls", "dispatch-command-palette");
        var controlled = Page.Locator("#dispatch-command-palette");
        await Expect(controlled).ToHaveCountAsync(1);
        await launcher.ClickAsync();
        await Expect(search).ToBeFocusedAsync();
        await Expect(controlled).ToHaveCountAsync(1);
        await Expect(dialog).ToHaveAttributeAsync("id", "dispatch-command-palette");
        await search.FillAsync("dispatch");
        await Expect(dialog.GetByRole(AriaRole.Option, new() { Name = "Archive dispatch draft", Exact = false })).ToBeDisabledAsync();
        await search.PressAsync("ArrowDown");
        await Expect(dialog.GetByRole(AriaRole.Option, new() { Name = "Export dispatch log", Exact = false }))
            .ToHaveAttributeAsync("aria-selected", "true");
        await search.PressAsync("Enter");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(demo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Log prepared for handover (1)");
        await Expect(launcher).ToBeFocusedAsync();
        await Expect(controlled).ToHaveCountAsync(1);

        await refresh.FocusAsync();
        await refresh.PressAsync("Control+k");
        await Expect(search).ToBeFocusedAsync();
        await search.FillAsync("night shipping");
        await Expect(dialog.GetByRole(AriaRole.Status)).ToHaveTextAsync("No matching commands");
        await Expect(search).ToHaveValueAsync("night shipping");
        await search.PressAsync("Tab");
        await Expect(dialog.GetByRole(AriaRole.Button, new() { Name = "Close dialog" })).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(refresh).ToBeFocusedAsync();

        await demo.GetByRole(AriaRole.Button, new() { Name = "Find a dispatch command" }).ClickAsync();
        await Expect(search).ToBeFocusedAsync();
        var archiveNavigation = Page.GetByRole(AriaRole.Navigation, new() { Name = "Archive destinations" });
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await archiveNavigation.GetByRole(AriaRole.Link, new() { Name = "Documentation and collaborative project history" })
            .EvaluateAsync("element => element.click()");
        await Expect(Page.Locator("#layout-workbench")).ToBeVisibleAsync();
        await Page.Keyboard.PressAsync("Control+k");
        await Expect(dialog).ToHaveCountAsync(0);
        await archiveNavigation.GetByRole(AriaRole.Link, new() { Name = "Approved records for the international operations review" }).ClickAsync();
        await Expect(Page.GetByTestId("tabs-runtime-status")).ToHaveTextAsync("Interactive runtime ready");
        await Expect(palette).ToHaveAttributeAsync("data-bzs-command-ready", "true");
        await refresh.FocusAsync();
        await refresh.PressAsync("Control+k");
        await Expect(dialog).ToHaveCountAsync(1);
        AssertNoUnexpectedBrowserErrors("command palette lifecycle");
    }
}
