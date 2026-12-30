using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class CompositionTests
{
    [CompositionFact]
    public async Task EdgeLightingKeepsValidationFocusAndActionsUsable()
    {
        BeginBrowserGateTest();
        // The first beam can finish before the driver returns from navigation.
        await Page.AddInitScriptAsync("""
            document.addEventListener("animationstart", event => {
                if (event.target.closest('[aria-label="Lit form"]')) window.litFormStarted = true;
            });
            """);
        await OpenAsync("composition-edges");
        var form = Page.GetByRole(AriaRole.Region, new() { Name = "Lit form" });
        var next = Button("Next lighting");
        var label = Page.Locator("output[aria-label='Lighting treatment']");
        await Page.WaitForFunctionAsync("() => window.litFormStarted === true", null, new() { Timeout = 4_000 });
        var first = await form.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled });
        foreach (var treatment in new[] { "Luminous edge", "Gradient stroke", "Pulse", "Spotlight" })
        {
            await next.ClickAsync();
            await Expect(label).ToHaveTextAsync(treatment);
            var current = await form.ScreenshotAsync(new() { Animations = ScreenshotAnimations.Disabled });
            Assert.NotEqual(first, current);
            first = current;
        }

        var field = Page.GetByRole(AriaRole.Textbox, new() { Name = "Card name" });
        await Button("Check card").ClickAsync();
        await Expect(field).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(field).ToHaveAccessibleDescriptionAsync("Enter a card name.");
        await Button("Check card").PressAsync("Shift+Tab");
        await ControlContrast.AssertFocusAsync(field);
        await Button("Save draft").ClickAsync();
        await Expect(Page.Locator("output[aria-label='Draft saves']")).ToHaveTextAsync("1");
        await Expect(Page.GetByText("Enter a card name.")).ToBeVisibleAsync();

        var small = await form.BoundingBoxAsync();
        await Button("Resize card").ClickAsync();
        await Expect(form).ToHaveCSSAsync("border-radius", "26px");
        var wide = await form.BoundingBoxAsync();
        Assert.True(wide!.Width > small!.Width);

        var lightColor = await form.EvaluateAsync<string>("form => getComputedStyle(form).color");
        await Button("Toggle dark theme").ClickAsync();
        await Page.WaitForFunctionAsync("""
            light => getComputedStyle(document.querySelector('[aria-label="Lit form"]')).color !== light
            """, lightColor);

        await next.ClickAsync();
        await Expect(label).ToHaveTextAsync("Travelling beam");
        await WaitForMotionAsync(form);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce, ForcedColors = ForcedColors.Active });
        await Page.WaitForFunctionAsync("""
            () => document.querySelector('[aria-label="Lit form"]').getAnimations({subtree: true}).length === 0
            """);
        await Expect(form).ToHaveCSSAsync("border-top-width", "2px");
        await Button("Check card").PressAsync("Shift+Tab");
        await Expect(field).ToBeFocusedAsync();
        Assert.True(await HasVisibleOutlineAsync(field));
        await Expect(field).ToHaveAccessibleDescriptionAsync("Enter a card name.");

        await Button("Toggle composition").ClickAsync();
        await Expect(form).ToHaveCSSAsync("border-top-style", "solid");
        await Expect(field).ToHaveAttributeAsync("aria-invalid", "true");
        await Button("Save draft").PressAsync("Enter");
        await Expect(Page.Locator("output[aria-label='Draft saves']")).ToHaveTextAsync("2");
        AssertNoUnexpectedBrowserErrors();
    }
}
