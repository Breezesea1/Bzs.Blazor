using System.Collections.Concurrent;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class CompositionTests
{
    [CompositionFact]
    public async Task TextTreatmentsKeepOneCompleteAccessibleVersionDuringReplacement()
    {
        BeginBrowserGateTest();
        await OpenAsync("composition-text");
        var region = Page.GetByRole(AriaRole.Region, new() { Name = "Text treatments" });
        var next = Button("Change text and total");
        await WaitForMotionAsync(region);
        var initial = await region.AriaSnapshotAsync();
        Assert.Contains("Welcome 欢迎", initial);
        Assert.Contains("工作进度", initial);
        Assert.Contains("Continue writing", initial);
        Assert.Contains("Gradient text", initial);
        Assert.Contains("Soft detail", initial);
        await AssertNumberAsync("1");
        Assert.All(await region.EvaluateAsync<int[]>("""
            region => [...region.children].map(treatment => treatment.getAnimations({ subtree: true }).length)
            """), count => Assert.True(count > 0));

        await next.ClickAsync();
        var interim = Page.GetByRole(AriaRole.Heading, new() { Name = "Editing 编辑中" });
        await Expect(interim).ToHaveCountAsync(1);
        await next.ClickAsync();
        var latest = Page.GetByRole(AriaRole.Heading, new() { Name = "Published 已发布" });
        await Expect(latest).ToHaveCountAsync(1);
        await AssertNumberAsync("3");
        var updated = await region.AriaSnapshotAsync();
        Assert.DoesNotContain("Editing 编辑中", updated);
        Assert.Equal(1, updated.Split("Published 已发布", StringSplitOptions.None).Length - 1);

        await Button("Toggle motion").ClickAsync();
        await AssertTextSettledAsync();
        await Expect(latest).ToBeVisibleAsync();
        await next.ClickAsync();
        await AssertNumberAsync("4");
        await AssertTextSettledAsync();

        await Button("Toggle motion").ClickAsync();
        await next.ClickAsync();
        await WaitForMotionAsync(region);
        await region.EvaluateAsync("region => window.removedText = region.getAnimations({ subtree: true })");
        await Button("Toggle composition").ClickAsync();
        await Expect(region).ToHaveCountAsync(0);
        Assert.All(await Page.EvaluateAsync<string[]>("() => window.removedText.map(a => a.playState)"),
            state => Assert.Equal("idle", state));
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Button("Toggle composition").ClickAsync();
        await Expect(latest).ToBeVisibleAsync();
        await AssertTextSettledAsync();
        await AssertNumberAsync("5");
        AssertNoUnexpectedBrowserErrors();
    }

    [CompositionFact]
    public async Task StaticTextUsesCompleteLocalizedContentWithoutAnimationAssets()
    {
        BeginBrowserGateTest();
        var requests = new ConcurrentQueue<string>();
        Page.Request += (_, request) => requests.Enqueue(request.Url);
        await Page.GotoAsync(new Uri(BaseUri, "composition-text-static").AbsoluteUri);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "资料已就绪" })).ToBeVisibleAsync();
        await Expect(Page.GetByText("1 234,50")).ToBeVisibleAsync();
        Assert.DoesNotContain(requests, url => url.Contains("/_content/Bzs.Blazor.Effects/", StringComparison.Ordinal)
            && url.EndsWith(".js", StringComparison.Ordinal));
        AssertNoUnexpectedBrowserErrors();
    }

    [CompositionFact]
    public async Task TextStaysVisuallyCompleteIfTheEffectStylesheetIsUnavailable()
    {
        BeginBrowserGateTest();
        await Page.RouteAsync("**/_content/Bzs.Blazor.Effects/halo.css",
            route => route.FulfillAsync(new() { ContentType = "text/css", Body = "" }));
        await Page.AddInitScriptAsync("""
            new MutationObserver(() => {
                const heading = document.querySelector('[aria-label="Text treatments"] h2');
                const painted = heading?.innerText.replace(/\s+/g, " ").trim() ?? "";
                if (painted.includes("Welcome 欢迎") && painted !== "Welcome 欢迎") {
                    window.sawSplitText = painted;
                }
            }).observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['hidden'] });
            """);
        await OpenAsync("composition-text");
        await Page.EvaluateAsync("""
            async () => {
                await customElements.whenDefined('bzs-effect-text');
                await new Promise(resolve => setTimeout(resolve, 350));
            }
            """);
        Assert.Null(await Page.EvaluateAsync<string?>("() => window.sawSplitText ?? null"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Welcome 欢迎" })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors();
    }

    private Task AssertNumberAsync(string thousands) =>
        Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 3 })).ToHaveAccessibleNameAsync($"{thousands} 234,50");

    private Task AssertTextSettledAsync() => Page.WaitForFunctionAsync("""
        () => document.querySelector('[aria-label="Text treatments"]')?.getAnimations({ subtree: true }).length === 0
        """);
}
