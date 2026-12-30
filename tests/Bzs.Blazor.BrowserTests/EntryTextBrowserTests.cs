using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class EntryTextBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task DeclinedStandaloneEntryRestoresTheSuppliedValueAndAcceptsACorrection()
    {
        BeginBrowserGateTest();
        await OpenFormsAsync();
        var field = Page.GetByLabel("Project code", new() { Exact = true });

        await field.FillAsync("Incorrect");
        await field.PressAsync("Tab");
        await Expect(Page.GetByText("Project code declined.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(field).ToHaveValueAsync("PRJ-2048");

        await field.FillAsync("PRJ-2050");
        await field.PressAsync("Tab");
        await Expect(Page.GetByText("Project code accepted.", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(field).ToHaveValueAsync("PRJ-2050");
        AssertNoUnexpectedBrowserErrors("standalone controlled entry");
    }

    [Fact]
    public async Task InvalidEntryKeepsItsFieldAssociationAndKeyboardFocusThroughCorrection()
    {
        BeginBrowserGateTest();
        await OpenFormsAsync();
        var field = Page.GetByRole(AriaRole.Textbox, new() { Name = "Work email", Exact = true });
        var status = Page.GetByTestId("profile-form-status");
        var initialName = await field.GetAttributeAsync("name");
        Assert.False(string.IsNullOrWhiteSpace(initialName));

        await field.FillAsync("incorrect");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }).ClickAsync();
        await Expect(status).ToHaveTextAsync("Correct the highlighted fields.");
        await Expect(field).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(field).ToHaveAccessibleDescriptionAsync("Used for approval notifications. Enter a valid work email.");
        Assert.Equal(86, await ControlContrast.BackgroundOpacityPercentAsync(field));

        await Page.GetByRole(AriaRole.Textbox, new() { Name = "Full name", Exact = true }).FocusAsync();
        await Page.Keyboard.PressAsync("Tab");
        await ControlContrast.AssertFocusAsync(field);
        await Expect(field).ToHaveAttributeAsync("aria-invalid", "true");
        Assert.Equal(100, await ControlContrast.BackgroundOpacityPercentAsync(field));

        await field.FillAsync("reviewer@example.com");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }).ClickAsync();
        await Expect(status).ToHaveTextAsync("Profile checks passed.");
        await Expect(field).ToHaveValueAsync("reviewer@example.com");
        await Expect(field).ToHaveAttributeAsync("name", initialName!);
        await Expect(field).ToHaveAccessibleDescriptionAsync("Used for approval notifications.");
        await Expect(Page.GetByLabel("Read-only identifier", new() { Exact = true })).ToHaveValueAsync("PRF-2048");
        await Expect(Page.GetByLabel("Disabled assignment", new() { Exact = true })).ToBeDisabledAsync();
        AssertNoUnexpectedBrowserErrors("field validation and correction");
    }

    [Fact]
    public async Task NativeFormNamingAndMultilineValueAreUsableBeforeTheInteractiveRuntime()
    {
        BeginBrowserGateTest();
        var staticPage = await NewObservedPageAsync(new() { JavaScriptEnabled = false });
        await staticPage.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));

        var form = staticPage.Locator("form").Filter(new() { Has = staticPage.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }) });
        var input = form.GetByRole(AriaRole.Textbox, new() { Name = "Full name", Exact = true });
        var notes = form.GetByLabel("Release notes", new() { Exact = true });
        await Expect(input).ToHaveAttributeAsync("name", "ActiveProfile.FullName");
        await Expect(notes).ToHaveAttributeAsync("name", "ActiveProfile.ReleaseNotes");
        await Expect(notes).ToHaveValueAsync("Review lighting and publish notes before the scheduled handoff.");

        await input.FillAsync("Static reviewer");
        await notes.FillAsync("Static line one\nStatic line two");
        await form.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }).ClickAsync();
        await Expect(staticPage.GetByTestId("profile-form-status")).ToHaveTextAsync("Profile checks passed.");
        await Expect(input).ToHaveValueAsync("Static reviewer");
        await Expect(notes).ToHaveValueAsync("Static line one\nStatic line two");
    }

    [Fact]
    public async Task PasswordRevealAndMultilineRerenderPreserveTheLiveEdit()
    {
        BeginBrowserGateTest();
        await OpenFormsAsync();
        var password = Page.GetByTestId("password-input-example");
        var seats = Page.GetByRole(AriaRole.Spinbutton, new() { Name = "Seats" });
        var notes = Page.GetByLabel("Release notes", new() { Exact = true });
        var status = Page.GetByTestId("profile-form-status");

        await password.FillAsync("An edited password");
        await password.EvaluateAsync("element => element.setSelectionRange(3, 9)");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Show password" }).ClickAsync();
        await Expect(password).ToHaveAttributeAsync("type", "text");
        await Expect(password).ToBeFocusedAsync();
        await Expect(password).ToHaveValueAsync("An edited password");
        await Expect(status).ToHaveTextAsync("Ready to validate the profile.");

        await notes.FillAsync("First line\nSecond line");
        await seats.FillAsync("0");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }).ClickAsync();
        await Expect(status).ToHaveTextAsync("Correct the highlighted fields.");
        await Expect(seats).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(seats).ToHaveAccessibleDescriptionAsync("Available seats for this profile. Choose between 1 and 99 seats.");
        await Expect(notes).ToHaveValueAsync("First line\nSecond line");

        await seats.FillAsync("12");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Validate profile" }).ClickAsync();
        await Expect(status).ToHaveTextAsync("Profile checks passed.");
        await Expect(seats).ToHaveValueAsync("12");
        await Expect(notes).ToHaveValueAsync("First line\nSecond line");
        AssertNoUnexpectedBrowserErrors("password, number and multiline entry");
    }

    private async Task OpenFormsAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
    }
}
