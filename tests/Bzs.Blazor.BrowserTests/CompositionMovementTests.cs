using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class CompositionTests
{
    [CompositionFact]
    public async Task ReplacementReversesTheSequenceAndOnlyCompletesTheLatestRun()
    {
        BeginBrowserGateTest();
        await OpenAsync("composition-movement");
        var scene = Page.GetByRole(AriaRole.Region, new() { Name = "Moving controls" });
        var first = Button("First step");
        var second = Button("Second step");
        var completions = Page.Locator("output[aria-label='Movement completions']");
        var resting = await first.BoundingBoxAsync();
        var restingStyle = await scene.EvaluateAsync<string>("scene => getComputedStyle(scene).borderRadius");

        await Button("Play movement").ClickAsync();
        await WaitForMotionAsync(scene);
        var forward = await InspectMovementAsync(scene);
        Assert.Contains("translate", forward.Properties);
        Assert.Contains("scale", forward.Properties);
        Assert.Contains("transform", forward.Properties);
        Assert.Contains("borderRadius", forward.Properties);
        Assert.Equal(2, forward.StaggerDelays.Length);
        Assert.True(forward.StaggerDelays[0] < forward.StaggerDelays[1]);

        await Button("Reverse movement").ClickAsync();
        await Page.WaitForFunctionAsync("""
            () => {
                const scene = document.querySelector('[aria-label="Moving controls"]');
                return scene?.getAnimations({ subtree: true }).some(animation =>
                    parseFloat(animation.effect.getKeyframes()[0].translate) > 0);
            }
            """, null, new() { Timeout = 4_000 });
        var reversed = await InspectMovementAsync(scene);
        Assert.True(reversed.StaggerDelays[0] > reversed.StaggerDelays[1]);
        await Expect(completions).ToHaveTextAsync("2");
        var after = await first.BoundingBoxAsync();
        Assert.Equal(resting!.X, after!.X, 1);
        Assert.Equal(resting.Y, after.Y, 1);
        await Expect(scene).ToHaveCSSAsync("border-radius", restingStyle);

        await Button("Play movement").ClickAsync();
        await WaitForMotionAsync(scene);
        await second.FocusAsync();
        await Expect(second).ToBeFocusedAsync();
        await Expect(completions).ToHaveTextAsync("2");
        Assert.Empty(await scene.EvaluateAsync<string[]>("scene => scene.getAnimations({ subtree: true }).map(a => a.playState)"));

        await Button("Play movement").ClickAsync();
        await WaitForMotionAsync(scene);
        await Button("Toggle motion").ClickAsync();
        await WaitForRestAsync();
        await Expect(completions).ToHaveTextAsync("2");
        await Expect(second).ToBeEnabledAsync();

        await Button("Toggle motion").ClickAsync();
        await Button("Play movement").ClickAsync();
        await WaitForMotionAsync(scene);
        await scene.EvaluateAsync("scene => window.removedMovement = scene.getAnimations({ subtree: true })");
        await Button("Toggle composition").ClickAsync();
        await Expect(scene).ToHaveCountAsync(0);
        Assert.All(await Page.EvaluateAsync<string[]>("() => window.removedMovement.map(a => a.playState)"),
            state => Assert.Equal("idle", state));

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Button("Toggle composition").ClickAsync();
        await first.FocusAsync();
        await Expect(first).ToBeFocusedAsync();
        await WaitForRestAsync();
        await Expect(completions).ToHaveTextAsync("2");
        AssertNoUnexpectedBrowserErrors();
    }

    private static Task WaitForMotionAsync(ILocator scene) => scene.EvaluateAsync("""
        scene => new Promise((resolve, reject) => {
            const limit = performance.now() + 4000;
            function check() {
                if (scene.getAnimations({subtree: true}).length > 0) resolve();
                else if (performance.now() >= limit) reject(new Error("No active movement"));
                else requestAnimationFrame(check);
            }
            check();
        })
        """);

    private Task WaitForRestAsync() => Page.WaitForFunctionAsync("""
        () => document.querySelector('[aria-label="Moving controls"]')?.getAnimations({ subtree: true }).length === 0
        """);

    private static Task<MovementObservation> InspectMovementAsync(ILocator scene) =>
        scene.EvaluateAsync<MovementObservation>("""
            scene => {
                const effects = scene.getAnimations({subtree: true}).map(animation => animation.effect);
                return {
                    Properties: effects.flatMap(effect => Object.keys(effect.getKeyframes()[0])),
                    StaggerDelays: [...scene.querySelectorAll('button')].flatMap(button =>
                        effects.filter(effect => effect.target === button).map(effect => effect.getTiming().delay))
                };
            }
            """);

    public sealed class MovementObservation
    {
        public string[] Properties { get; set; } = [];
        public int[] StaggerDelays { get; set; } = [];
    }
}
