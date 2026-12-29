using System.Collections.Concurrent;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class CompositionTests : BrowserGatePageTest
{
    private static Uri BaseUri => new(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);

    [CompositionTheory]
    [InlineData("wasm")]
    [InlineData("auto")]
    public async Task CompositionRunsWithTheConsumersInteractiveRenderer(string runtime)
    {
        BeginBrowserGateTest(runtime);
        var requests = new ConcurrentQueue<Uri>();
        Page.Request += (_, request) => requests.Enqueue(new Uri(request.Url));
        await Page.GotoAsync(new Uri(BaseUri, $"composition-{runtime}").AbsoluteUri);
        var play = Button("Play composition");
        await Expect(play).ToBeEnabledAsync();
        var renderer = await Page.Locator("output[aria-label='Composition renderer']").InnerTextAsync();
        if (runtime == "wasm")
        {
            Assert.Equal("WebAssembly", renderer);
        }
        else
        {
            Assert.Contains(renderer, new[] { "Server", "WebAssembly" });
        }

        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.StartsWith("/_content/Bzs.Blazor.Effects/", StringComparison.Ordinal));
        await play.ClickAsync();
        await Expect(Completed).ToHaveTextAsync("1");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "本地组件" })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Status).Filter(new() { HasText = "Composition ready" })).ToBeVisibleAsync();
        Assert.Contains(requests, uri => uri.AbsolutePath.Contains("/_content/Bzs.Blazor.Effects/Components/Composition/BzsEffect.", StringComparison.Ordinal)
            && uri.AbsolutePath.EndsWith(".razor.js", StringComparison.Ordinal));
        Assert.All(requests, uri => Assert.Equal(BaseUri.Authority, uri.Authority));
        AssertNoUnexpectedBrowserErrors();
    }

    [CompositionFact]
    public async Task HaloAndFadeComposeWithoutReplacingFocusedContent()
    {
        BeginBrowserGateTest();
        var requests = new ConcurrentQueue<Uri>();
        Page.Request += (_, request) => requests.Enqueue(new Uri(request.Url));

        await OpenAsync();
        await Expect(Completed).ToHaveTextAsync("1");
        var card = Page.GetByRole(AriaRole.Region, new() { Name = "Composed card" });
        var note = Page.GetByRole(AriaRole.Textbox, new() { Name = "Card note" });
        await note.FillAsync("Keep this draft");
        await using var originalNote = (await note.ElementHandleAsync())!;
        var originalHalo = await card.ScreenshotAsync();
        await note.PressAsync("F2");
        await Expect(note).ToBeFocusedAsync();
        await Expect(note).ToHaveValueAsync("Keep this draft");
        await Expect(Completed).ToHaveTextAsync("1");
        var changedHalo = await card.ScreenshotAsync();
        Assert.NotEqual(originalHalo, changedHalo);
        await note.PressAsync("F3");
        await Expect(note).ToBeFocusedAsync();
        Assert.True(await originalNote.EvaluateAsync<bool>("note => note === document.activeElement"));
        var removedHalo = await card.ScreenshotAsync();
        Assert.NotEqual(changedHalo, removedHalo);

        await Button("Replay fade").ClickAsync();
        await Expect(Completed).ToHaveTextAsync("2");
        await Button("Save changes").PressAsync("Enter");
        await Expect(Page.Locator("output[aria-label='Saved changes']")).ToHaveTextAsync("1");

        await Button("Toggle motion").ClickAsync();
        await Button("Replay fade").ClickAsync();
        await note.FocusAsync();
        Assert.True(await HasVisibleOutlineAsync(note));
        await Expect(Completed).ToHaveTextAsync("2");
        await Button("Toggle motion").ClickAsync();
        await Button("Toggle composition").ClickAsync();
        await Expect(note).ToHaveCountAsync(0);
        Assert.False(await originalNote.EvaluateAsync<bool>("note => note.isConnected"));
        await Button("Toggle composition").ClickAsync();
        await Expect(Completed).ToHaveTextAsync("3");

        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Button("Replay fade").ClickAsync();
        await Expect(Completed).ToHaveTextAsync("3");
        await Expect(note).ToBeEditableAsync();
        Assert.All(requests, uri => Assert.Equal(BaseUri.Authority, uri.Authority));
        Assert.Contains(requests, uri => uri.AbsolutePath.EndsWith("/halo.css", StringComparison.Ordinal));

        requests.Clear();
        await Page.GotoAsync(new Uri(BaseUri, "static-smoke").AbsoluteUri);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Static SSR package smoke" })).ToBeVisibleAsync();
        Assert.DoesNotContain(requests, uri => uri.AbsolutePath.Contains("/_content/Bzs.Blazor.Effects/", StringComparison.Ordinal));
        AssertNoUnexpectedBrowserErrors();
    }

    private ILocator Completed => Page.Locator("output[aria-label='Completed sequences']");
    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private async Task OpenAsync(string route = "composition-smoke")
    {
        await Page.GotoAsync(new Uri(BaseUri, route).AbsoluteUri);
        await Expect(Button("Toggle composition")).ToBeEnabledAsync();
    }

    private static Task<bool> HasVisibleOutlineAsync(ILocator locator) =>
        locator.EvaluateAsync<bool>("""
            element => {
                const style = getComputedStyle(element);
                return style.outlineStyle !== 'none' && parseFloat(style.outlineWidth) > 0;
            }
            """);

    private sealed class CompositionFactAttribute : FactAttribute
    {
        public CompositionFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "combined")
            {
                Skip = "Run with the combined package-only consumer in scripts/verify-release.ps1.";
            }
        }
    }

    private sealed class CompositionTheoryAttribute : TheoryAttribute
    {
        public CompositionTheoryAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "combined")
            {
                Skip = "Run with the combined package-only consumer in scripts/verify-release.ps1.";
            }
        }
    }
}
