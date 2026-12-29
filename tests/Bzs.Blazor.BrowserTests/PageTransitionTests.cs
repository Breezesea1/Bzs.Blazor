using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class PageTransitionTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task ANewNavigationAndBackInterruptThePreviousTransitionAndMoveFocus()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        await SelectKind().SelectOptionAsync("Ripple");
        await Destination("Library").PressAsync("Enter");
        await Expect(Page).ToHaveURLAsync(new Regex(@"transitionDestination=library"));
        await Expect(Heading("Library signal")).ToBeFocusedAsync();

        var stage = Page.GetByTestId("effects-transition-stage");
        await Page.WaitForFunctionAsync("() => document.querySelector('[data-testid=effects-transition-stage]')?.getAnimations({subtree:true}).length === 1");
        await using var first = await stage.EvaluateHandleAsync("stage => stage.getAnimations({subtree:true})[0]");
        await Destination("Observatory").ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(@"transitionDestination=observatory"));
        await Expect(Heading("Observatory signal")).ToBeFocusedAsync();
        Assert.Equal("idle", await first.EvaluateAsync<string>("animation => animation.playState"));

        await Page.GoBackAsync();
        await Expect(Page).ToHaveURLAsync(new Regex(@"transitionDestination=library"));
        await Expect(Heading("Library signal")).ToBeFocusedAsync();
        await Expect(Heading("Observatory signal")).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("() => document.querySelector('[data-testid=effects-transition-stage]')?.getAnimations({subtree:true}).length === 0");
        AssertNoUnexpectedBrowserErrors("interrupted navigation");
    }

    [Fact]
    public async Task ReducedMotionAndMotionOffKeepRealDestinationsImmediatelyReachable()
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await LoadAsync();
        await SelectKind().SelectOptionAsync("Pixelation");
        await Destination("Library").PressAsync("Enter");
        await Expect(Heading("Library signal")).ToBeFocusedAsync();
        Assert.Equal(0, await ActiveAnimationsAsync());

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.NoPreference });
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Turn off transitions" }).CheckAsync();
        await Destination("Observatory").PressAsync("Enter");
        await Expect(Heading("Observatory signal")).ToBeFocusedAsync();
        Assert.Equal(0, await ActiveAnimationsAsync());
        AssertNoUnexpectedBrowserErrors("motion preferences");
    }

    [Fact]
    public async Task EachTreatmentPlaysOnARealDestinationAndUnsupportedDistortionFallsBack()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        var stage = Page.GetByTestId("effects-transition-stage");
        foreach (var (kind, link, property) in new[]
        {
            ("Fade", "Library", "opacity"),
            ("Ripple", "Observatory", "clipPath"),
            ("Distortion", "Library", "backdropFilter"),
            ("Pixelation", "Observatory", "backgroundSize"),
            ("Shape", "Library", "clipPath"),
        })
        {
            await SelectKind().SelectOptionAsync(kind);
            await Destination(link).ClickAsync();
            await Expect(Heading($"{link} signal")).ToBeFocusedAsync();
            var supported = await Page.EvaluateAsync<bool>(
                """property => property !== "backdropFilter" || CSS.supports("backdrop-filter", "blur(1px)")""", property);
            var expected = supported ? property : "opacity";
            Assert.True(await stage.EvaluateAsync<bool>(
                "(stage, property) => property in stage.getAnimations({subtree:true})[0].effect.getKeyframes()[0]", expected),
                $"{kind} should animate {expected}.");
        }

        await Page.EvaluateAsync("""
            () => {
                const supports = CSS.supports.bind(CSS);
                CSS.supports = (...args) => args[0] !== "backdrop-filter" && supports(...args);
            }
            """);
        await SelectKind().SelectOptionAsync("Distortion");
        await Destination("Observatory").ClickAsync();
        await Expect(Heading("Observatory signal")).ToBeFocusedAsync();
        Assert.True(await stage.EvaluateAsync<bool>(
            "stage => 'opacity' in stage.getAnimations({subtree:true})[0].effect.getKeyframes()[0]"));
        AssertNoUnexpectedBrowserErrors("transition treatments");
    }

    private Task<int> ActiveAnimationsAsync() => Page.GetByTestId("effects-transition-stage")
        .EvaluateAsync<int>("stage => stage.getAnimations({subtree:true}).length");

    private ILocator SelectKind() => Page.GetByRole(AriaRole.Combobox, new() { Name = "Transition effect" });

    private ILocator Destination(string name) => Page.GetByRole(AriaRole.Navigation, new() { Name = "Transition destinations" })
        .GetByRole(AriaRole.Link, new() { Name = name, Exact = true });

    private ILocator Heading(string name) => Page.GetByRole(AriaRole.Heading, new() { Name = name, Exact = true });

    private async Task LoadAsync()
    {
        var url = new Uri(new Uri(server.Urls.Root()), "labs/effects?culture=en-US");
        await Page.GotoAsync(url.AbsoluteUri);
        await Expect(SelectKind()).ToBeEnabledAsync();
    }
}
