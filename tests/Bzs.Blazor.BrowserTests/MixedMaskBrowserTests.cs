using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class MixedMaskBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task EarlierServerRenderLeavesTheNewerBookingEditAndSelectionInPlace()
    {
        BeginBrowserGateTest();
        var render = new RenderGate(Page);
        await render.InstallAsync();
        var (code, submit, result) = await OpenAcceptedBookingAsync();

        await render.HoldRepliesAsync();
        await code.FocusAsync();
        await code.EvaluateAsync("input => input.setSelectionRange(3, 3)");
        await code.PressAsync("Backspace");
        await Expect(code).ToHaveValueAsync("M-42");
        await render.WaitForRenderAsync();

        await render.HoldRequestsAsync();
        await code.PressAsync("X");
        await code.PressAsync("Shift+ArrowRight");
        await Expect(code).ToHaveValueAsync("MX-42");
        var element = await code.ElementHandleAsync();
        await Page.WaitForFunctionAsync("input => input.selectionStart === 2 && input.selectionEnd === 3", element);

        try
        {
            await render.ReleaseRepliesAsync();
            await Expect(code).ToHaveAttributeAsync("aria-invalid", "true");
            await Expect(code).ToHaveValueAsync("MX-42", new() { Timeout = 3000 });
            await Page.WaitForFunctionAsync("input => input.selectionStart === 2 && input.selectionEnd === 3", element);
        }
        finally
        {
            await render.ReleaseRequestsAsync();
        }

        await Expect(code).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Page.WaitForFunctionAsync("input => input.selectionStart === 2 && input.selectionEnd === 3", element);
        await submit.ClickAsync();
        await Expect(result.GetByText("MX-42", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("booking correction across a delayed render");
    }

    [Fact]
    public async Task ADeclinedBatchRestoresTheAcceptedValueOnlyIfItsEditIsStillCurrent()
    {
        BeginBrowserGateTest();
        var render = new RenderGate(Page);
        await render.InstallAsync();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var batch = Page.GetByRole(AriaRole.Textbox, new() { Name = "Batch code", Exact = true });
        var pin = Page.GetByRole(AriaRole.Textbox, new() { Name = "Confirmation PIN", Exact = true });
        var status = Page.GetByTestId("entry-structured-status");
        var submit = Page.GetByRole(AriaRole.Button, new() { Name = "Check codes", Exact = true });
        await batch.FillAsync("1234");
        await pin.FillAsync("5678");
        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("Checked batch 1234 and a 4-digit PIN.");

        await render.HoldRepliesAsync();
        await batch.FillAsync("9999");
        await Expect(batch).ToHaveValueAsync("99-99");
        await render.WaitForRenderAsync();
        await render.HoldRequestsAsync();
        try
        {
            await batch.FillAsync("9876");
            await render.ReleaseRepliesAsync();
            await Expect(status).ToHaveTextAsync("Batch code declined.");
            await Expect(batch).ToHaveValueAsync("98-76", new() { Timeout = 3000 });
        }
        finally
        {
            await render.ReleaseRequestsAsync();
        }

        await submit.ClickAsync();
        await Expect(status).ToHaveTextAsync("Checked batch 9876 and a 4-digit PIN.");
        await batch.FillAsync("9999");
        await Expect(status).ToHaveTextAsync("Batch code declined.");
        await Expect(batch).ToHaveValueAsync("98-76");
        AssertNoUnexpectedBrowserErrors("declined edits across a delayed render");
    }

    [Fact]
    public async Task BackspaceAfterTheBookingCodeSeparatorKeepsTheDigitsAvailableForCorrection()
    {
        BeginBrowserGateTest();
        var (code, submit, result) = await OpenAcceptedBookingAsync();

        await code.PressAsync("End");
        await code.PressAsync("ArrowLeft");
        await code.PressAsync("ArrowLeft");
        await code.PressAsync("Backspace");

        await Expect(code).ToHaveValueAsync("M-42");
        await Expect(code).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(code).ToBeFocusedAsync();
        await Page.WaitForFunctionAsync("input => input.selectionStart === 1 && input.selectionEnd === 1",
            await code.ElementHandleAsync());

        await code.PressAsync("X");
        await Expect(code).ToHaveValueAsync("MX-42");
        await Expect(code).Not.ToHaveAttributeAsync("aria-invalid", "true");

        await submit.ClickAsync();
        await Expect(result.GetByText("MX-42", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("mixed booking code correction");
    }

    [Fact]
    public async Task ASelectionInTheDigitGroupCanBeReplacedWhileTheLetterGroupIsIncomplete()
    {
        BeginBrowserGateTest();
        var (code, submit, _) = await OpenAcceptedBookingAsync();

        await code.PressAsync("Home");
        await code.PressAsync("ArrowRight");
        await code.PressAsync("Shift+ArrowRight");
        await code.PressAsync("Delete");
        await Expect(code).ToHaveValueAsync("M-42");
        await Expect(code).ToHaveAttributeAsync("aria-invalid", "true");

        await submit.ClickAsync();
        var status = Page.GetByRole(AriaRole.Status, new() { Name = "Submission status", Exact = true });
        await Expect(status).ToHaveTextAsync("Correct the highlighted fields and submit again.");
        await code.FocusAsync();
        await code.EvaluateAsync("input => input.setSelectionRange(2, 3)");
        if (Browser.BrowserType.Name == "chromium")
        {
            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
            await Page.EvaluateAsync("() => navigator.clipboard.writeText('a7')");
            await code.PressAsync("Control+v");
        }
        else
        {
            await Page.Keyboard.InsertTextAsync("a7");
        }

        await Expect(code).ToHaveValueAsync("M-72");
        await Expect(code).ToHaveAttributeAsync("aria-invalid", "true");
        await Page.WaitForFunctionAsync("input => input.selectionStart === 3 && input.selectionEnd === 3",
            await code.ElementHandleAsync());
        AssertNoUnexpectedBrowserErrors("mixed booking code selection and replacement");
    }

    private async Task<(ILocator Code, ILocator Submit, ILocator Result)> OpenAcceptedBookingAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Appointment, DemoDestinationUrls.English));
        var code = Page.GetByRole(AriaRole.Textbox, new() { Name = "Demo booking code", Exact = true });
        await Expect(code).ToBeEnabledAsync();
        await code.FillAsync("ME42");
        await Expect(code).ToHaveValueAsync("ME-42");

        var submit = Page.GetByRole(AriaRole.Button, new() { Name = "Confirm appointment", Exact = true });
        var result = Page.GetByRole(AriaRole.Region, new() { Name = "Accepted appointment", Exact = true });
        await submit.ClickAsync();
        await Expect(result.GetByText("ME-42", new() { Exact = true })).ToBeVisibleAsync();
        return (code, submit, result);
    }
}
