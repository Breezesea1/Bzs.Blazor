using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class EntryStructuredBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task MaskAndPinSupportBoundaryEditingPasteRejectionAndOneFieldValidation()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var batch = Page.GetByRole(AriaRole.Textbox, new() { Name = "Batch code", Exact = true });
        var pin = Page.GetByRole(AriaRole.Textbox, new() { Name = "Confirmation PIN", Exact = true });
        var status = Page.GetByTestId("entry-structured-status");
        var submit = Page.GetByRole(AriaRole.Button, new() { Name = "Check codes", Exact = true });

        await batch.PressSequentiallyAsync("1234");
        await Expect(batch).ToHaveValueAsync("12-34");
        await batch.PressAsync("Home");
        await batch.PressAsync("ArrowRight");
        await batch.PressAsync("ArrowRight");
        await batch.PressAsync("ArrowRight");
        await batch.PressAsync("Backspace");
        await Expect(batch).ToHaveValueAsync("13-4");
        await Expect(batch).ToBeFocusedAsync();
        await Page.WaitForFunctionAsync("element => element.selectionStart === 1", await batch.ElementHandleAsync());

        await pin.FillAsync("12a");
        await Expect(pin).ToHaveValueAsync("12");
        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("Complete both codes.");
        await Expect(batch).ToHaveAccessibleDescriptionAsync("Enter four digits. The example reserves 99-99. Complete all positions in the requested format.");
        await Expect(pin).ToHaveAccessibleDescriptionAsync("Enter a 4-digit code. Enter all 4 digits.");
        await Expect(batch).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(pin).ToHaveAttributeAsync("aria-invalid", "true");

        await PasteAsync(batch, "98-a76");
        await Expect(batch).ToHaveValueAsync("98-76");
        await PasteAsync(pin, "98-a76");
        await Expect(pin).ToHaveValueAsync("9876");
        await pin.PressAsync("ArrowLeft");
        await pin.PressAsync("Backspace");
        await Expect(pin).ToHaveValueAsync("986");
        await pin.PressAsync("7");
        await Expect(pin).ToHaveValueAsync("9876");

        await batch.FillAsync("9999");
        await Expect(status).ToHaveTextAsync("Batch code declined.");
        await Expect(batch).ToHaveValueAsync("98-76");
        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("Checked batch 9876 and a 4-digit PIN.");
        await Expect(batch).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(pin).Not.ToHaveAttributeAsync("aria-invalid", "true");
        AssertNoUnexpectedBrowserErrors("structured entry and validation");
    }

    private async Task PasteAsync(ILocator input, string text)
    {
        await input.SelectTextAsync();
        if (Browser.BrowserType.Name == "chromium")
        {
            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
            await Page.EvaluateAsync("text => navigator.clipboard.writeText(text)", text);
            await input.PressAsync("Control+v");
        }
        else
        {
            await Page.Keyboard.InsertTextAsync(text);
        }
    }
}
