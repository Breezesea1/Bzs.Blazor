using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ColorDraftBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData("#AABBCC", true)]
    [InlineData("not a colour", false)]
    public async Task EnterInHexEditorLeavesDraftOpenWithoutSubmitting(string draft, bool valid)
    {
        BeginBrowserGateTest(valid ? "valid" : "invalid");
        await OpenFixtureAsync();
        var picker = Page.GetByRole(AriaRole.Button, new() { Name = "Brand colour" });
        await picker.ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose a colour" });
        var hex = dialog.GetByRole(AriaRole.Textbox, new() { Name = "Hexadecimal colour" });
        var apply = dialog.GetByRole(AriaRole.Button, new() { Name = "Apply colour" });
        await Expect(hex).ToBeFocusedAsync();
        await hex.FillAsync(draft);
        if (valid)
        {
            await Expect(dialog.GetByRole(AriaRole.Img, new() { Name = "Preview #AABBCC" })).ToBeVisibleAsync();
        }
        else
        {
            await Expect(hex).ToHaveAttributeAsync("aria-invalid", "true");
            await Expect(hex).ToHaveAccessibleDescriptionAsync("Enter a colour in #RRGGBB notation.");
            await Expect(dialog.GetByRole(AriaRole.Img)).ToHaveCountAsync(0);
            await Expect(apply).ToBeDisabledAsync();
        }

        // Observe the native submit event so the negative assertion cannot race the server.
        var submit = Page.GetByRole(AriaRole.Button, new() { Name = "Submit appointment" });
        await submit.EvaluateAsync("""
            button => {
                window.colorDraftSubmissions = 0;
                button.form.addEventListener('submit', () => window.colorDraftSubmissions++);
            }
            """);
        await hex.PressAsync("Enter");
        Assert.Equal(0, await Page.EvaluateAsync<int>("window.colorDraftSubmissions"));
        await Expect(Page.GetByText("Appointments submitted: 0")).ToBeVisibleAsync();
        await Expect(hex).ToBeFocusedAsync();
        await Expect(hex).ToHaveValueAsync(draft);
        await Expect(picker).ToContainTextAsync("#112233");

        await hex.FillAsync("#AABBCC");
        await Expect(apply).ToBeEnabledAsync();
        await apply.PressAsync("Enter");
        await Expect(picker).ToBeFocusedAsync();
        await Expect(picker).ToContainTextAsync("#AABBCC");
        await Expect(Page.GetByText("Appointments submitted: 0")).ToBeVisibleAsync();
        await submit.ClickAsync();
        await Expect(Page.GetByText("Appointments submitted: 1")).ToBeVisibleAsync();
        Assert.Equal(1, await Page.EvaluateAsync<int>("window.colorDraftSubmissions"));
        AssertNoUnexpectedBrowserErrors();
    }

    [Theory]
    [InlineData("light")]
    [InlineData("dark")]
    public async Task EscapeDiscardsChannelChangesAndApplyNotifiesOnlyTheColourField(string theme)
    {
        BeginBrowserGateTest(theme);
        await OpenFixtureAsync(dark: theme == "dark");
        var picker = Page.GetByRole(AriaRole.Button, new() { Name = "Brand colour" });
        await picker.PressAsync("Space");
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Choose a colour" });
        var hex = dialog.GetByRole(AriaRole.Textbox, new() { Name = "Hexadecimal colour" });
        var blue = dialog.GetByRole(AriaRole.Button, new() { Name = "Blue", Exact = true });
        var red = dialog.GetByRole(AriaRole.Slider, new() { Name = "Red" });

        await Expect(hex).ToBeFocusedAsync();
        await Expect(dialog).ToHaveCSSAsync("color-scheme", theme);
        var unselectedFill = await blue.EvaluateAsync<string>("swatch => getComputedStyle(swatch).backgroundColor");
        await blue.PressAsync("Space");
        await Expect(blue).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(blue).Not.ToHaveCSSAsync("background-color", unselectedFill);
        await Expect(blue).ToHaveCSSAsync("border-color", "rgba(0, 0, 0, 0)");
        await Expect(hex).ToHaveValueAsync("#2864C8");
        await Expect(dialog.GetByRole(AriaRole.Img, new() { Name = "Preview #2864C8" })).ToBeVisibleAsync();

        await red.PressAsync("ArrowRight");
        await Expect(red).ToHaveValueAsync("41");
        await Expect(hex).ToHaveValueAsync("#2964C8");
        await Expect(dialog.GetByRole(AriaRole.Img, new() { Name = "Preview #2964C8" })).ToBeVisibleAsync();
        await red.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(picker).ToBeFocusedAsync();
        await Expect(picker).ToContainTextAsync("#112233");
        Assert.Equal("Fields changed: none", await Page.GetByText("Fields changed:").TextContentAsync());
        await Expect(Page.GetByText("Form modified: no")).ToBeVisibleAsync();

        await picker.PressAsync("Space");
        await Expect(hex).ToHaveValueAsync("#112233");
        await red.PressAsync("ArrowRight");
        await Expect(hex).ToHaveValueAsync("#122233");
        await dialog.GetByRole(AriaRole.Button, new() { Name = "Apply colour" }).PressAsync("Enter");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(picker).ToBeFocusedAsync();
        await Expect(picker).ToContainTextAsync("#122233");
        await Expect(Page.GetByText("Fields changed:")).ToHaveTextAsync("Fields changed: Colour");
        await Expect(Page.GetByText("Form modified: yes")).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors();
    }

    private async Task OpenFixtureAsync(bool dark = false)
    {
        var path = $"test/color-draft?culture={DemoDestinationUrls.English}&dark={dark}";
        var response = await Page.GotoAsync(new Uri(new Uri(server.Urls.Root()), path).AbsoluteUri);
        Assert.True(response?.Ok);
    }
}
