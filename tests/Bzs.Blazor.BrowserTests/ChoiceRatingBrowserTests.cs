using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ChoiceRatingBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task RatingCommitsOneRequestPerChoiceAndCanBeClearedValidatedAndChosenAgain()
    {
        BeginBrowserGateTest();
        var demo = await OpenAsync(Page);
        var rating = demo.GetByRole(AriaRole.Radiogroup, new() { Name = "Experience rating" });
        var status = demo.GetByRole(AriaRole.Status);
        var requests = demo.GetByTestId("rating-requests");
        var clear = demo.GetByRole(AriaRole.Button, new() { Name = "Clear rating" });

        await Expect(status).ToHaveTextAsync("Not rated");
        await Expect(clear).ToBeDisabledAsync();
        var one = rating.GetByRole(AriaRole.Radio, new() { Name = "1 of 5" });
        await demo.Locator("label[for='choice-review-rating-option-1']").ClickAsync();
        await Expect(one).ToBeFocusedAsync();
        await one.PressAsync("Space");
        await Expect(requests).ToHaveTextAsync("Rating requests · 1");
        await Expect(status).ToHaveTextAsync("1 of 5");
        await one.PressAsync("ArrowRight");
        await Expect(rating.GetByRole(AriaRole.Radio, new() { Name = "2 of 5" })).ToBeCheckedAsync();
        await Expect(requests).ToHaveTextAsync("Rating requests · 2");
        var four = rating.GetByRole(AriaRole.Radio, new() { Name = "4 of 5" });
        await four.ClickAsync();
        await Expect(four).ToBeCheckedAsync();
        await Expect(requests).ToHaveTextAsync("Rating requests · 3");

        var policy = demo.GetByRole(AriaRole.Checkbox, new() { Name = "Keep accepted rating" });
        await policy.CheckAsync();
        await rating.GetByRole(AriaRole.Radio, new() { Name = "5 of 5" }).ClickAsync();
        await clear.ClickAsync();
        await Expect(requests).ToHaveTextAsync("Rating requests · 5");
        await Expect(four).ToBeCheckedAsync();
        await Expect(status).ToHaveTextAsync("4 of 5");
        await policy.UncheckAsync();
        await clear.PressAsync("Space");
        await Expect(requests).ToHaveTextAsync("Rating requests · 6");
        await Expect(status).ToHaveTextAsync("Not rated");
        await Expect(clear).ToBeFocusedAsync();
        await demo.GetByRole(AriaRole.Button, new() { Name = "Validate rating" }).ClickAsync();
        await Expect(demo.GetByRole(AriaRole.Alert)).ToHaveTextAsync("Choose an experience rating.");
        await Expect(rating).ToHaveAccessibleDescriptionAsync("Choose an experience rating.");

        await one.PressAsync("Space");
        await Expect(requests).ToHaveTextAsync("Rating requests · 7");
        await Expect(one).ToBeCheckedAsync();
        await Expect(demo.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        if (Environment.GetEnvironmentVariable("BZS_CHOICE_EVIDENCE") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            await demo.ScreenshotAsync(new() { Path = Path.Combine(directory, "editable-readonly-disabled-ratings.png") });
        }
    }

    [Fact]
    public async Task TouchSetsEditableRatingAndLeavesReadOnlyAndDisabledRatingsInert()
    {
        BeginBrowserGateTest();
        var touch = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ViewportSize = new() { Width = 396, Height = 850 },
        });
        var demo = await OpenAsync(touch);
        var editable = demo.GetByRole(AriaRole.Radiogroup, new() { Name = "Experience rating" });
        var readOnly = demo.GetByRole(AriaRole.Group, new() { Name = "Published rating", Exact = true });
        var disabled = demo.GetByRole(AriaRole.Radiogroup, new() { Name = "Disabled rating" });
        await Expect(readOnly).ToHaveAccessibleDescriptionAsync("4 of 5");
        await Expect(readOnly.GetByRole(AriaRole.Radio)).ToHaveCountAsync(0);
        await Expect(disabled).ToBeDisabledAsync();
        await Expect(disabled.GetByRole(AriaRole.Radio, new() { Name = "2 of 5" })).ToBeCheckedAsync();

        await readOnly.TapAsync();
        await disabled.GetByRole(AriaRole.Radio, new() { Name = "5 of 5" }).TapAsync(new() { Force = true });
        await editable.GetByRole(AriaRole.Radio, new() { Name = "3 of 5" }).TapAsync();
        await Expect(editable.GetByRole(AriaRole.Radio, new() { Name = "3 of 5" })).ToBeCheckedAsync();
        await Expect(demo.GetByTestId("rating-requests")).ToHaveTextAsync("Rating requests · 1");
        await Expect(readOnly).ToHaveAccessibleDescriptionAsync("4 of 5");
        await Expect(disabled.GetByRole(AriaRole.Radio, new() { Name = "2 of 5" })).ToBeCheckedAsync();
    }

    private async Task<ILocator> OpenAsync(IPage page)
    {
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Feedback, DemoDestinationUrls.English));
        await Expect(page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        return page.GetByTestId("rating-demo");
    }
}
