using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class CompositionTests
{
    [CompositionFact]
    public async Task PointerEffectsLeaveHitTargetsAndNativeActivationIntact()
    {
        BeginBrowserGateTest();
        await OpenAsync("composition-pointer");
        var card = Page.GetByRole(AriaRole.Region, new() { Name = "Pointer card" });
        var primary = Button("Primary action");
        var disabled = Button("Unavailable action");
        var counts = Page.Locator("output[aria-label='Pointer action counts']");
        var label = Page.Locator("output[aria-label='Pointer treatment']");
        var cardBounds = (await card.BoundingBoxAsync())!;
        var primaryBounds = await primary.BoundingBoxAsync();

        await AssertPointerDecorationAsync(cardBounds);
        await Expect(counts).ToHaveTextAsync("0 / 0 / 0");

        await Button("Next response").ClickAsync();
        await Expect(label).ToHaveTextAsync("Trail");
        await AssertPointerDecorationAsync(cardBounds);

        await Button("Next response").ClickAsync();
        await Expect(label).ToHaveTextAsync("Ripple");
        await primary.HoverAsync();
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(1, 1);
        await Page.Mouse.UpAsync();
        await Expect(counts).ToHaveTextAsync("0 / 0 / 0");
        Assert.False(await HasRippleAsync(card));
        await primary.ClickAsync();
        await Expect(counts).ToHaveTextAsync("1 / 0 / 0");
        Assert.True(await HasRippleAsync(card));

        var disabledBounds = (await disabled.BoundingBoxAsync())!;
        await Page.Mouse.ClickAsync(disabledBounds.X + disabledBounds.Width / 2, disabledBounds.Y + disabledBounds.Height / 2);
        await Expect(disabled).ToBeDisabledAsync();
        await Expect(counts).ToHaveTextAsync("1 / 0 / 0");

        foreach (var treatment in new[] { "Following light", "Tilt" })
        {
            await Button("Next response").ClickAsync();
            await Expect(label).ToHaveTextAsync(treatment);
            await AssertPointerDecorationAsync(cardBounds);
            var currentBounds = (await primary.BoundingBoxAsync())!;
            Assert.Equal(primaryBounds!.X, currentBounds.X, 1);
            Assert.Equal(primaryBounds.Y, currentBounds.Y, 1);
            Assert.Equal(primaryBounds.Width, currentBounds.Width, 1);
        }

        await Button("Neighbour action").ClickAsync();
        await primary.PressAsync("Enter");
        await Expect(counts).ToHaveTextAsync("2 / 1 / 0");
        await Button("Toggle motion").ClickAsync();
        await Expect(Button("Toggle motion")).ToHaveAttributeAsync("aria-pressed", "true");
        await AssertTiltAsync(card, cardBounds, false);

        await Button("Toggle motion").ClickAsync();
        await Expect(Button("Toggle motion")).ToHaveAttributeAsync("aria-pressed", "false");
        await AssertTiltAsync(card, cardBounds, true);
        await using var oldCard = (await card.ElementHandleAsync())!;
        await Button("Toggle composition").ClickAsync();
        await Expect(card).ToHaveCountAsync(0);
        Assert.Equal(0, await oldCard.EvaluateAsync<int>("""
            async card => {
                let reads = 0;
                card.getBoundingClientRect = () => { reads++; return {width: 50, height: 50, left: 0, top: 0}; };
                card.dispatchEvent(new PointerEvent('pointermove', { pointerType: 'mouse', isPrimary: true, clientX: 5, clientY: 10 }));
                await new Promise(requestAnimationFrame);
                return reads;
            }
            """));
        await Button("Toggle composition").ClickAsync();
        await AssertPointerDecorationAsync((await card.BoundingBoxAsync())!);
        await primary.PressAsync("Space");
        await Expect(counts).ToHaveTextAsync("3 / 1 / 0");
        await Page.GetByRole(AriaRole.Link, new() { Name = "Plain package page" }).ClickAsync();
        await Expect(card).ToHaveCountAsync(0);
        AssertNoUnexpectedBrowserErrors();
    }

    [CompositionFact]
    public async Task TouchAndKeyboardEachActivateTheIntendedButtonOnce()
    {
        BeginBrowserGateTest();
        var touchPage = await NewObservedPageAsync(new() { HasTouch = true });
        await touchPage.GotoAsync(new Uri(BaseUri, "composition-pointer").AbsoluteUri);
        var next = touchPage.GetByRole(AriaRole.Button, new() { Name = "Next response" });
        await next.TapAsync();
        await next.TapAsync();
        await Expect(touchPage.Locator("output[aria-label='Pointer treatment']")).ToHaveTextAsync("Ripple");
        var primary = touchPage.GetByRole(AriaRole.Button, new() { Name = "Primary action" });
        var counts = touchPage.Locator("output[aria-label='Pointer action counts']");
        await primary.TapAsync();
        await Expect(counts).ToHaveTextAsync("1 / 0 / 0");
        await primary.PressAsync("Enter");
        await Expect(counts).ToHaveTextAsync("2 / 0 / 0");
        await touchPage.GetByRole(AriaRole.Button, new() { Name = "Neighbour action" }).TapAsync();
        await Expect(counts).ToHaveTextAsync("2 / 1 / 0");
        AssertNoUnexpectedBrowserErrors();
    }

    private async Task AssertPointerDecorationAsync(LocatorBoundingBoxResult bounds)
    {
        // Observe the ornament without including the controls' own Interaction Light.
        var strip = new PageScreenshotOptions
        {
            Clip = new() { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = 24 },
        };
        await Page.Mouse.MoveAsync(1, 1);
        await PaintAsync();
        var before = await Page.ScreenshotAsync(strip);
        await Page.Mouse.MoveAsync(bounds.X + 16, bounds.Y + 11);
        await PaintAsync();
        var after = await Page.ScreenshotAsync(strip);
        Assert.False(before.AsSpan().SequenceEqual(after));
    }

    private Task PaintAsync() => Page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");

    private async Task AssertTiltAsync(ILocator card, LocatorBoundingBoxResult bounds, bool changes)
    {
        await Page.Mouse.MoveAsync(1, 1);
        await PaintAsync();
        var before = await PaintedTransformsAsync(card);
        await Page.Mouse.MoveAsync(bounds.X + 16, bounds.Y + 11);
        await PaintAsync();
        var after = await PaintedTransformsAsync(card);
        Assert.Equal(changes, !before.SequenceEqual(after));
    }

    private static Task<string[]> PaintedTransformsAsync(ILocator card) => card.EvaluateAsync<string[]>("""
        card => [...card.querySelectorAll('[aria-hidden="true"], [aria-hidden="true"] *')]
            .map(ornament => getComputedStyle(ornament).transform)
        """);

    private static Task<bool> HasRippleAsync(ILocator card) => card.EvaluateAsync<bool>("""
        card => card.getAnimations({subtree: true}).some(animation =>
            animation.effect.getKeyframes()[0].transform === 'scale(0.2)')
        """);
}
