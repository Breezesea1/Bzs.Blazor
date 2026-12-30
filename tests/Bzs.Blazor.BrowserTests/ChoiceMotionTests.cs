using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ChoiceMotionTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(AriaRole.Switch, "Publishing notifications", false)]
    [InlineData(AriaRole.Checkbox, "Confirm publishing", true)]
    public async Task RapidReversalSubmitsTheLastAcceptedChoice(AriaRole role, string name, bool initial)
    {
        BeginBrowserGateTest(name);
        var render = new RenderGate(Page);
        await render.InstallAsync();
        var demo = await OpenAsync(Page);
        var input = demo.GetByRole(role, new() { Name = name, Exact = true });
        var requests = demo.GetByRole(AriaRole.Status);
        await Expect(input).ToBeCheckedAsync(new() { Checked = initial });
        await input.FocusAsync();
        await render.HoldRepliesAsync();
        await input.PressAsync("Space");
        await render.WaitForRenderAsync();
        await render.HoldRequestsAsync();
        try
        {
            await input.PressAsync("Space");
            await render.ReleaseRepliesAsync();
            await Expect(requests).ToHaveTextAsync("Choice requests · 1");
            await Expect(input).ToBeFocusedAsync();
            Assert.Equal(initial, await input.EvaluateAsync<bool>("input => input.checked"));
        }
        finally
        {
            await render.ReleaseRequestsAsync();
        }

        await Expect(requests).ToHaveTextAsync("Choice requests · 2");
        await Expect(input).ToBeFocusedAsync();
        Assert.Equal(initial, await input.EvaluateAsync<bool>("input => input.checked"));
        Assert.Equal(initial ? "true" : null,
            await input.EvaluateAsync<string?>("input => new FormData(input.form).get(input.name)"));
        await Expect(input).ToBeCheckedAsync(new() { Checked = initial });
        AssertNoUnexpectedBrowserErrors("rapid reversal of a controlled choice");
    }

    [Fact]
    public async Task SwitchAndSegmentedIndicatorsSlideAcrossTheirTracks()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync("window.choiceCspViolations = []; document.addEventListener('securitypolicyviolation', event => window.choiceCspViolations.push(event.violatedDirective));");
        var demo = await OpenAsync(Page);
        var switchInput = demo.GetByRole(AriaRole.Switch, new() { Name = "Publishing notifications" });
        var thumb = demo.Locator(".bzs-toggle__thumb");
        var track = demo.Locator(".bzs-toggle__track");
        var response = await Page.APIRequest.GetAsync(Page.Url);
        Assert.Contains("style-src 'self'", response.Headers["content-security-policy"]);

        await AssertSlideAsync(demo, thumb, () => switchInput.PressAsync("Space"), "switch");
        await Expect(switchInput).ToBeCheckedAsync();
        var switchInset = await track.EvaluateAsync<double>("el => el.getBoundingClientRect().right - el.firstElementChild.getBoundingClientRect().right");
        Assert.InRange(switchInset, 2.5, 3.5);

        var workflow = demo.GetByRole(AriaRole.Radiogroup, new() { Name = "Publishing workflow" });
        var draft = workflow.GetByRole(AriaRole.Radio, new() { Name = "Draft" });
        var published = workflow.GetByRole(AriaRole.Radio, new() { Name = "Published and archived" });
        var indicator = workflow.Locator("[data-bzs-radio-indicator]");
        await Expect(indicator).ToBeVisibleAsync();
        await AssertSlideAsync(demo, indicator, () => draft.PressAsync("ArrowRight"), "segments");
        await Expect(published).ToBeCheckedAsync();
        await Expect(published).ToBeFocusedAsync();
        await Expect(indicator).ToHaveCSSAsync("border-top-left-radius", "7px");
        var inset = await workflow.EvaluateAsync<double>("el => el.getBoundingClientRect().right - el.querySelector('[data-bzs-radio-indicator]').getBoundingClientRect().right");
        Assert.InRange(inset, 2.5, 3.5);
        Assert.Empty(await Page.EvaluateAsync<string[]>("window.choiceCspViolations"));
    }

    [Fact]
    public async Task TouchAndKeyboardKeepAcceptedValuesWhenRequestsAreDeclined()
    {
        BeginBrowserGateTest();
        var touch = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ViewportSize = new() { Width = 400, Height = 900 },
        });
        var demo = await OpenAsync(touch);
        var checkbox = demo.GetByRole(AriaRole.Checkbox, new() { Name = "Confirm publishing" });
        var switchInput = demo.GetByRole(AriaRole.Switch, new() { Name = "Publishing notifications" });
        var draft = demo.GetByRole(AriaRole.Radio, new() { Name = "Draft" });
        var blocked = demo.GetByRole(AriaRole.Radio, new() { Name = "In review" });
        var published = demo.GetByRole(AriaRole.Radio, new() { Name = "Published and archived" });
        var indicator = demo.Locator("[data-bzs-radio-indicator]");
        await Expect(indicator).ToBeVisibleAsync();
        var acceptedPosition = (await indicator.BoundingBoxAsync())!.X;
        var policy = demo.GetByRole(AriaRole.Checkbox, new() { Name = "Keep accepted choices" });
        await policy.TapAsync();
        await checkbox.TapAsync();
        await switchInput.TapAsync();
        await published.TapAsync();
        await Expect(demo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Choice requests · 3");
        await Expect(checkbox).ToBeCheckedAsync();
        await Expect(switchInput).Not.ToBeCheckedAsync();
        await Expect(draft).ToBeCheckedAsync();
        await Expect(published).Not.ToBeCheckedAsync();
        Assert.Equal(acceptedPosition, (await indicator.BoundingBoxAsync())!.X);

        await Expect(blocked).ToBeDisabledAsync();
        await blocked.TapAsync(new() { Force = true });
        await Expect(demo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Choice requests · 3");

        await policy.TapAsync();
        await checkbox.TapAsync();
        await switchInput.TapAsync();
        await draft.PressAsync("ArrowRight");
        await Expect(demo.GetByRole(AriaRole.Status)).ToHaveTextAsync("Choice requests · 6");
        await Expect(checkbox).Not.ToBeCheckedAsync();
        await Expect(switchInput).ToBeCheckedAsync();
        await Expect(published).ToBeCheckedAsync();
        await demo.GetByRole(AriaRole.Radio, new() { Name = "Newsletter" }).TapAsync();
        await Expect(demo.GetByRole(AriaRole.Radio, new() { Name = "Newsletter" })).ToBeCheckedAsync();
    }

    [Fact]
    public async Task MotionPreferencesKeepSelectionValidationAndKeyboardFocusVisible()
    {
        BeginBrowserGateTest();
        var demo = await OpenAsync(Page);
        var checkbox = demo.GetByRole(AriaRole.Checkbox, new() { Name = "Confirm publishing" });
        var switchInput = demo.GetByRole(AriaRole.Switch, new() { Name = "Publishing notifications" });
        var workflow = demo.GetByRole(AriaRole.Radiogroup, new() { Name = "Publishing workflow" });
        var draft = workflow.GetByRole(AriaRole.Radio, new() { Name = "Draft" });
        var thumb = demo.Locator(".bzs-toggle__thumb");
        var indicator = workflow.Locator("[data-bzs-radio-indicator]");
        var motion = demo.GetByRole(AriaRole.Combobox, new() { Name = "Selection motion" });
        await motion.SelectOptionAsync("Off");
        await Expect(thumb).ToHaveCSSAsync("transition-duration", "0s");
        Assert.All(await TransitionDurationsAsync(indicator), duration => Assert.Equal("0s", duration));
        await switchInput.PressAsync("Space");
        await Expect(switchInput).ToBeCheckedAsync();
        await motion.SelectOptionAsync("Smooth");
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce, ForcedColors = ForcedColors.Active });
        await Expect(checkbox).ToHaveCSSAsync("transition-duration", "0s");
        await Expect(thumb).ToHaveCSSAsync("transition-duration", "0s");
        Assert.All(await TransitionDurationsAsync(indicator), duration => Assert.Equal("0s", duration));

        await demo.GetByRole(AriaRole.Button, new() { Name = "Check publishing rules" }).PressAsync("Enter");
        await Expect(demo.GetByRole(AriaRole.Alert)).ToHaveCountAsync(3);
        await Expect(checkbox).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(switchInput).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(workflow).ToHaveAttributeAsync("aria-invalid", "true");
        await switchInput.PressAsync("Shift+Tab");
        await Expect(checkbox).ToBeFocusedAsync();
        await Expect(checkbox).ToBeCheckedAsync();
        await Expect(checkbox).ToHaveCSSAsync("outline-width", "2px");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(switchInput).ToBeFocusedAsync();
        await Expect(switchInput).ToBeCheckedAsync();
        await Expect(demo.Locator(".bzs-toggle__track")).ToHaveCSSAsync("outline-width", "2px");
        await Page.Keyboard.PressAsync("Tab");
        await Expect(draft).ToBeFocusedAsync();
        await Expect(draft).ToBeCheckedAsync();
        await Expect(workflow.GetByText("Draft", new() { Exact = true }).Locator("..")).ToHaveCSSAsync("outline-width", "2px");
        await CaptureAsync(demo, "selected-invalid-focused");
    }

    private async Task<ILocator> OpenAsync(IPage page)
    {
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Feedback, DemoDestinationUrls.English));
        await Expect(page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        return page.GetByTestId("selection-demo");
    }

    private static Task<string[]> TransitionDurationsAsync(ILocator target) => target.EvaluateAsync<string[]>(
        "el => getComputedStyle(el).transitionDuration.split(',').map(value => value.trim())");

    private async Task AssertSlideAsync(ILocator demo, ILocator indicator, Func<Task> activate, string artifact)
    {
        var start = (await indicator.BoundingBoxAsync())!.X;
        await indicator.EvaluateAsync(
            """
            el => {
                window.choiceAnimations = null;
                el.addEventListener('transitionrun', () => {
                    // The last segment is wider than the first. Measure its position and size
                    // at the same point in time, including on browsers using physical properties.
                    const horizontal = ['inset-inline-start', 'left', 'right'];
                    const geometry = [...horizontal, 'inline-size', 'width'];
                    const transitions = el.getAnimations().filter(animation =>
                        geometry.includes(animation.transitionProperty));
                    if (!transitions.some(animation => horizontal.includes(animation.transitionProperty))) return;
                    window.choiceAnimations = transitions;
                    for (const animation of window.choiceAnimations) {
                        animation.pause();
                        animation.currentTime = 90;
                    }
                }, { once: true });
            }
            """);
        await activate();
        await Page.WaitForFunctionAsync("window.choiceAnimations?.length > 0");
        var middle = (await indicator.BoundingBoxAsync())!.X;
        var durations = await Page.EvaluateAsync<int[]>("window.choiceAnimations.map(animation => animation.effect.getTiming().duration)");
        Assert.All(durations, duration => Assert.Equal(180, duration));
        await CaptureAsync(demo, $"{artifact}-midpoint");
        await Page.EvaluateAsync(
            """
            async () => {
                for (const animation of window.choiceAnimations) animation.finish();
                await Promise.all(window.choiceAnimations.map(animation => animation.finished));
            }
            """);
        var end = (await indicator.BoundingBoxAsync())!.X;
        Assert.True(start < middle && middle < end, $"Expected continued movement at 90 ms, saw {start}, {middle}, {end}.");
    }

    private static async Task CaptureAsync(ILocator target, string name)
    {
        if (Environment.GetEnvironmentVariable("BZS_CHOICE_EVIDENCE") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            await target.ScreenshotAsync(new() { Path = Path.Combine(directory, $"{name}.png") });
        }
    }
}
