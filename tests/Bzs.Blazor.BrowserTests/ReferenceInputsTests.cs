using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed partial class ReferenceInputsTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task TextInputCanUpdateOnEachKeystroke()
    {
        var (preview, setting) = await OpenExampleAsync("text-input", "Text input", "Update while typing");
        var input = preview.GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        await input.FillAsync("Harbor");
        await Expect(Result(preview, "Project name · Harbor")).ToHaveCountAsync(0);
        await input.PressAsync("Tab");
        await Expect(Result(preview, "Project name · Harbor")).ToBeVisibleAsync();

        await setting.PressAsync("Space");
        await Expect(Page.GetByRole(AriaRole.Region, new() { Name = "Interactive example" }).Locator("pre code"))
            .ToContainTextAsync("Alternate = true");
        await input.FillAsync("Orchard");
        await Expect(Result(preview, "Project name · Orchard")).ToBeVisibleAsync();
        await Expect(input).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("text input reference");
    }


    [Fact]
    public async Task FieldLabelsNativeInputAndDescribesRequiredError()
    {
        var (preview, setting) = await OpenExampleAsync("field", "Field", "Require a team name");
        var input = Named(preview, AriaRole.Textbox, "Team name");
        await Expect(input).ToHaveAccessibleDescriptionAsync("Shown on the team directory.");
        await input.FillAsync("Studio");
        await Expect(Result(preview, "Team name · Studio")).ToBeVisibleAsync();
        await input.ClearAsync();
        await setting.ClickAsync();
        await Expect(input).ToHaveAccessibleDescriptionAsync("Shown on the team directory. Enter a team name.");
        await Expect(preview.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Enter a team name.");
        await input.FillAsync("Workshop");
        await Expect(preview.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        await Expect(Result(preview, "Team name · Workshop")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task TextAreaExpandsWithoutLosingMultilineNotes()
    {
        var (preview, setting) = await OpenExampleAsync("text-area", "Text area", "Show more lines");
        var notes = Named(preview, AriaRole.Textbox, "Release notes");
        await Expect(notes).ToHaveAttributeAsync("rows", "2");
        await notes.FillAsync("Review\nPublish");
        await notes.PressAsync("Tab");
        await Expect(Result(preview, "Lines · 2")).ToBeVisibleAsync();
        await setting.ClickAsync();
        await Expect(notes).ToHaveAttributeAsync("rows", "5");
        await Expect(notes).ToHaveValueAsync("Review\nPublish");
    }

    [Fact]
    public async Task NumberInputUsesConfiguredStep()
    {
        var (preview, setting) = await OpenExampleAsync("number-input", "Number input", "Count in fives");
        var seats = Named(preview, AriaRole.Spinbutton, "Seats");
        await seats.FillAsync("10");
        await seats.PressAsync("Tab");
        await Expect(Result(preview, "Seats · 10")).ToBeVisibleAsync();
        await Expect(seats).ToHaveAttributeAsync("step", "1");
        await setting.ClickAsync();
        await Expect(seats).ToHaveAttributeAsync("step", "5");
        await seats.PressAsync("ArrowUp");
        await seats.PressAsync("Tab");
        await Expect(Result(preview, "Seats · 15")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task PasswordRevealPreservesDraft()
    {
        var (preview, setting) = await OpenExampleAsync("password-input", "Password input", "Allow password reveal");
        var password = preview.GetByLabel("Example password", new() { Exact = true });
        var reveal = Named(preview, AriaRole.Button, "Show password");
        await Expect(reveal).ToHaveCountAsync(0);
        await password.FillAsync("draft123");
        await password.PressAsync("Tab");
        await Expect(Result(preview, "Characters · 8")).ToBeVisibleAsync();
        await setting.ClickAsync();
        await reveal.PressAsync("Enter");
        await Expect(password).ToHaveAttributeAsync("type", "text");
        await Expect(password).ToHaveValueAsync("draft123");
        await Expect(Named(preview, AriaRole.Button, "Hide password")).ToBeFocusedAsync();
    }

    [Fact]
    public async Task MaskedInputFormatsCodeAndCanMakeItReadOnly()
    {
        var (preview, setting) = await OpenExampleAsync("masked-input", "Masked input", "Make the code read-only");
        var code = Named(preview, AriaRole.Textbox, "Batch code");
        await code.FillAsync("1234");
        await Expect(code).ToHaveValueAsync("12-34");
        await Expect(Result(preview, "Batch code · 1234")).ToBeVisibleAsync();
        await setting.ClickAsync();
        await Expect(code).Not.ToBeEditableAsync();
        await Expect(code).ToHaveValueAsync("12-34");
    }

    [Fact]
    public async Task PinInputKeepsItsValueAndValidationInSyncWhenLengthChanges()
    {
        var (preview, setting) = await OpenExampleAsync("pin-input", "PIN input", "Use six digits");
        var code = Named(preview, AriaRole.Textbox, "Verification code");
        await code.FillAsync("0012");
        await Expect(Result(preview, "Digits entered · 4")).ToBeVisibleAsync();
        await setting.ClickAsync();
        await Expect(code).ToHaveAccessibleDescriptionAsync("Enter a 6-digit code. Enter all 6 digits.");
        await code.PressAsync("End");
        await code.PressSequentiallyAsync("34");
        var count = preview.GetByRole(AriaRole.Status);
        await Expect(code).ToHaveValueAsync("001234");
        await Expect(count).ToHaveTextAsync("Digits entered · 6");
        await Expect(code).Not.ToHaveAttributeAsync("aria-invalid", "true");

        await setting.ClickAsync();
        await Expect(code).ToHaveValueAsync("0012");
        await Expect(count).ToHaveTextAsync("Digits entered · 4");
        await Expect(code).ToHaveAccessibleDescriptionAsync("Enter a 4-digit code.");
        await Expect(code).Not.ToHaveAttributeAsync("aria-invalid", "true");

        await setting.ClickAsync();
        await Expect(code).ToHaveAccessibleDescriptionAsync("Enter a 6-digit code. Enter all 6 digits.");
        await Expect(code).ToHaveValueAsync("0012");
        await Expect(count).ToHaveTextAsync("Digits entered · 4");
        await Expect(code).ToHaveAttributeAsync("aria-invalid", "true");
    }

    private static ILocator Named(ILocator scope, AriaRole role, string name) =>
        scope.GetByRole(role, new() { Name = name, Exact = true });

    private static ILocator Result(ILocator scope, string text) => scope.GetByText(text, new() { Exact = true });

    private async Task<(ILocator Preview, ILocator Setting)> OpenExampleAsync(
        string slug, string title, string setting, bool chinese = false)
    {
        var culture = chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English;
        BeginBrowserGateTest(culture, slug);
        var address = new Uri(new Uri(server.Urls.Root()), $"components/{slug}?culture={culture}");
        var response = await Page.GotoAsync(address.AbsoluteUri);
        Assert.True(response?.Ok, $"{address.PathAndQuery} returned {response?.Status}");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(title);
        var preview = Named(Page.GetByRole(AriaRole.Main), AriaRole.Group, chinese ? "组件预览" : "Component preview");
        var settings = Named(Page.GetByRole(AriaRole.Main), AriaRole.Group, chinese ? "示例设置" : "Example settings");
        var settingButton = Named(settings, AriaRole.Button, setting);
        await Expect(settingButton).ToBeEnabledAsync();
        return (preview, settingButton);
    }
}
