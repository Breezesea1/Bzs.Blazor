using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class OverlayDemoTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task ControlledDialogSupportsKeyboardOnlyActivationFocusTrapEscapeAndRestoration()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();

        var trigger = Page.GetByTestId("open-controlled-dialog");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(trigger).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Space");

        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" });
        var primary = dialog.GetByTestId("controlled-dialog-primary");
        var cancel = dialog.GetByTestId("controlled-dialog-cancel");
        var nested = dialog.GetByTestId("open-nested-service-dialog");

        await Expect(dialog).ToBeVisibleAsync();
        await Expect(primary).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Tab");
        await Expect(cancel).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(nested).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(primary).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(nested).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Enter");
        await Expect(dialog).ToBeVisibleAsync();
        await Expect(primary).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
    }

    [Fact]
    public async Task ControlledDialogFocusTrapSkipsDynamicallyInsertedNonTabbableControls()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();

        await Page.GetByTestId("open-controlled-dialog").ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" });
        var primary = dialog.GetByTestId("controlled-dialog-primary");
        var nested = dialog.GetByTestId("open-nested-service-dialog");
        await Expect(dialog).ToBeVisibleAsync();

        await dialog.EvaluateAsync(
            """
            panel => {
                const programmaticOnly = document.createElement('button');
                programmaticOnly.type = 'button';
                programmaticOnly.setAttribute('tabindex', '-1');
                programmaticOnly.dataset.testid = 'dynamic-programmatic-only-control';

                const disabledFieldset = document.createElement('fieldset');
                disabledFieldset.disabled = true;
                const disabledFieldsetControl = document.createElement('button');
                disabledFieldsetControl.type = 'button';
                disabledFieldsetControl.dataset.testid = 'dynamic-fieldset-disabled-control';
                disabledFieldset.append(disabledFieldsetControl);

                panel.append(programmaticOnly, disabledFieldset);
            }
            """);

        await Expect(dialog.GetByTestId("dynamic-programmatic-only-control"))
            .ToHaveAttributeAsync("tabindex", "-1");
        await Expect(dialog.GetByTestId("dynamic-fieldset-disabled-control")).ToBeDisabledAsync();

        await nested.FocusAsync();
        await Page.Keyboard.PressAsync("Tab");
        await Expect(primary).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(nested).ToBeFocusedAsync();
    }

    [Fact]
    public async Task ControlledDialogHonorsTheConfiguredBackdropPolicy()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();

        var trigger = Page.GetByTestId("open-controlled-dialog");
        await trigger.ClickAsync();

        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" });
        await Expect(dialog).ToBeVisibleAsync();
        await GetDialogBackdrop(dialog).ClickAsync(new() { Position = new Position { X = 4, Y = 4 } });
        await Expect(dialog).ToBeVisibleAsync();

        await dialog.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);

        await Page.GetByLabel("Allow dialog backdrop dismissal").CheckAsync();
        await trigger.ClickAsync();
        await Expect(dialog).ToBeVisibleAsync();
        await GetDialogBackdrop(dialog).ClickAsync(new() { Position = new Position { X = 4, Y = 4 } });
        await Expect(dialog).ToHaveCountAsync(0);
    }

    [Theory]
    [InlineData(false, "Controlled dialog", "open-controlled-dialog", "0.24s")]
    [InlineData(false, "Modal drawer", "open-modal-drawer", "0.28s")]
    [InlineData(true, "Controlled dialog", "open-controlled-dialog", "0s")]
    [InlineData(true, "Modal drawer", "open-modal-drawer", "0s")]
    public async Task PanelDepthAndMotionFollowTheUserPreference(bool reduce, string name, string id, string duration)
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = reduce ? ReducedMotion.Reduce : ReducedMotion.NoPreference });
        await GoToOverlaysAsync();
        var trigger = Page.GetByTestId(id);
        await trigger.FocusAsync();
        await trigger.PressAsync("Enter");
        var panel = Page.GetByRole(AriaRole.Dialog, new() { Name = name });
        await Expect(panel).ToBeVisibleAsync();
        var initialFocus = id == "open-modal-drawer" ? "close-modal-drawer" : "controlled-dialog-primary";
        await Expect(panel.GetByTestId(initialFocus)).ToBeFocusedAsync();
        Assert.Equal(duration, await panel.EvaluateAsync<string>("el => getComputedStyle(el).animationDuration"));
        Assert.NotEqual("none", await panel.EvaluateAsync<string>("el => getComputedStyle(el).boxShadow"));
        Assert.Equal("20px", await panel.EvaluateAsync<string>("el => getComputedStyle(el).borderTopLeftRadius"));
        await Page.Keyboard.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();
        await Page.WaitForFunctionAsync("() => document.body.style.overflow === ''");
    }

    [Fact]
    public async Task DrawersExposePlacementModalSemanticsAndScrollLocking()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();

        await Page.GetByTestId("open-modal-drawer").ClickAsync();
        var modalDrawer = Page.GetByRole(AriaRole.Dialog, new() { Name = "Modal drawer" });
        await Expect(modalDrawer).ToBeVisibleAsync();
        await Expect(modalDrawer).ToHaveAttributeAsync("data-bzs-drawer", "end");
        await Expect(modalDrawer).ToHaveAttributeAsync("aria-modal", "true");
        await Page.WaitForFunctionAsync("() => document.body.style.overflow === 'hidden'");

        await modalDrawer.PressAsync("Escape");
        await Expect(modalDrawer).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("() => document.body.style.overflow === ''");

        await Page.GetByTestId("open-nonmodal-drawer").ClickAsync();
        var nonmodalDrawer = Page.GetByRole(AriaRole.Dialog, new() { Name = "Nonmodal drawer" });
        await Expect(nonmodalDrawer).ToBeVisibleAsync();
        await Expect(nonmodalDrawer).ToHaveAttributeAsync("data-bzs-drawer", "start");
        await Expect(nonmodalDrawer).Not.ToHaveAttributeAsync("aria-modal", "true");
        await Page.WaitForFunctionAsync("() => document.body.style.overflow === ''");
        await Expect(nonmodalDrawer.GetByTestId("close-nonmodal-drawer")).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(Page.GetByTestId("show-host-toast")).ToBeFocusedAsync();
        await Expect(nonmodalDrawer).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Expect(nonmodalDrawer).ToHaveCountAsync(0);
    }

    [Fact]
    public async Task EscapeFromALowerDialogOnlyClosesTheTopNonmodalDrawer()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();

        await Page.GetByTestId("open-controlled-dialog").ClickAsync();
        var controlledDialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" });
        await Expect(controlledDialog).ToBeVisibleAsync();

        await Page.GetByTestId("open-nonmodal-drawer").DispatchEventAsync("click");
        var nonmodalDrawer = Page.GetByRole(AriaRole.Dialog, new() { Name = "Nonmodal drawer" });
        await Expect(nonmodalDrawer).ToBeVisibleAsync();
        await Expect(nonmodalDrawer.GetByTestId("close-nonmodal-drawer")).ToBeFocusedAsync();

        var lowerDialogFocus = controlledDialog.GetByTestId("controlled-dialog-primary");
        await lowerDialogFocus.FocusAsync();
        await Expect(lowerDialogFocus).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Expect(nonmodalDrawer).ToHaveCountAsync(0);
        await Expect(controlledDialog).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ServiceDialogReturnsTypedResultAndTheHostRendersToasts()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();

        await Page.GetByTestId("open-service-dialog").ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Service dialog" });
        await Expect(dialog).ToBeVisibleAsync();
        await Expect(dialog.GetByTestId("service-dialog-content"))
            .ToContainTextAsync("Approve the staged overlay workflow?");
        await dialog.GetByTestId("service-dialog-complete").ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId("service-dialog-result")).ToHaveTextAsync("Completed: true");

        await Page.GetByTestId("show-host-toast").ClickAsync();
        var toast = Page.GetByRole(AriaRole.Status, new() { Name = "Overlay host toast" });
        await Expect(toast).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("overlays-host")).ToContainTextAsync("Host toast");
    }

    [Fact]
    public async Task EscapeDuringMountBelongsToTheNewlyRenderedDialog()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();
        await Page.GetByTestId("open-controlled-dialog").ClickAsync();
        var first = Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" });
        await Expect(first.GetByTestId("controlled-dialog-primary")).ToBeFocusedAsync();

        // Press Escape as the new content enters the document, before the
        // server's next post-render interop call can register the inner panel.
        await Page.EvaluateAsync("""
            () => {
                const observer = new MutationObserver(() => {
                    const inner = document.querySelector('[data-testid=service-dialog-content]')?.closest('[role=dialog]');
                    if (!inner) return;
                    observer.disconnect();
                    inner.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
                });
                observer.observe(document.body, { childList: true, subtree: true });
            }
            """);
        await first.GetByTestId("open-nested-service-dialog").ClickAsync();
        await Expect(Page.GetByTestId("service-dialog-result")).ToContainTextAsync("Dismissed", new() { Timeout = 5000 });
        await Expect(Page.GetByRole(AriaRole.Dialog, new() { Name = "Service dialog" })).ToHaveCountAsync(0);
        await Expect(first).ToBeVisibleAsync();
        await Expect(first.GetByTestId("open-nested-service-dialog")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task NestedServiceDialogClosesBeforeTheControlledDialog()
    {
        BeginBrowserGateTest();
        await GoToOverlaysAsync();

        await Page.GetByTestId("open-controlled-dialog").ClickAsync();
        var controlledDialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Controlled dialog" });
        await Expect(controlledDialog).ToBeVisibleAsync();

        await controlledDialog.GetByTestId("open-nested-service-dialog").ClickAsync();
        var serviceDialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Service dialog" });
        await Expect(serviceDialog).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Dialog)).ToHaveCountAsync(2);

        await serviceDialog.PressAsync("Escape");
        await Expect(serviceDialog).ToHaveCountAsync(0);
        await Expect(controlledDialog).ToBeVisibleAsync();
        await Expect(controlledDialog.GetByTestId("open-nested-service-dialog")).ToBeFocusedAsync();

        await controlledDialog.PressAsync("Escape");
        await Expect(controlledDialog).ToHaveCountAsync(0);
    }

    private async Task GoToOverlaysAsync()
    {
        // The page renders through DemoText, which defaults to zh-Hans, so every English assertion
        // below depends on this navigation naming the culture.
        await Page.GotoAsync(
            server.Urls.To(DemoCatalogDestinations.Overlays, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("overlays-runtime-status"))
            .ToHaveTextAsync("Interactive runtime ready");
    }

    private static ILocator GetDialogBackdrop(ILocator dialog) =>
        dialog.Locator("xpath=..").Locator("[data-bzs-backdrop='dialog']");
}
