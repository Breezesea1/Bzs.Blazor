using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class LensEffectsPackageSmokeTests : BrowserGatePageTest
{
    private static Uri BaseUri => new(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);

    [CombinedPackageFact]
    public async Task OneShaderFeedsTwoCoreSurfacesAndCanBeRemovedDuringValidation()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync("""
            window.sceneContexts = [];
            const getContext = HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext = function (type, ...options) {
                const context = getContext.call(this, type, ...options);
                if (type.startsWith('webgl') && context && !sceneContexts.includes(context)) sceneContexts.push(context);
                return context;
            };
            """);
        await Page.GotoAsync(new Uri(BaseUri, "lens-shared-smoke").AbsoluteUri);
        await Expect(Button("Remove source")).ToBeEnabledAsync(new() { Timeout = 8_000 });
        var edit = Page.GetByRole(AriaRole.Region, new() { Name = "Edit scene" });
        var review = Page.GetByRole(AriaRole.Region, new() { Name = "Review scene" });
        var draft = edit.GetByRole(AriaRole.Textbox, new() { Name = "Scene name" });
        var producer = Page.Locator("#shared-wave-frame");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(producer).ToBeAttachedAsync();
        await ExpectMovingPatternAsync(edit, review, producer);
        Assert.Equal(2, await Page.EvaluateAsync<int>("sceneContexts.length"));

        await draft.FillAsync("ab");
        var error = Page.GetByText("Enter at least four characters.", new() { Exact = true });
        await Expect(error).ToBeVisibleAsync();
        await draft.EvaluateAsync("input => { window.originalDraft = input; input.setSelectionRange(0, 1); }");
        var foreground = await draft.EvaluateAsync<string>("input => getComputedStyle(input).color");

        await ClickWithoutFocusAsync("Remove review surface");
        await Expect(review).ToHaveCountAsync(0);
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await ClickWithoutFocusAsync("Remove source");
        await Expect(producer).ToHaveCountAsync(0);
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Page.WaitForFunctionAsync("() => sceneContexts.length === 2 && sceneContexts.filter(gl => gl.isContextLost()).length === 1");
        await Expect(draft).ToBeFocusedAsync();
        await Expect(draft).ToHaveValueAsync("ab");
        await Expect(error).ToBeVisibleAsync();
        await Expect(draft).ToHaveCSSAsync("color", foreground);
        Assert.True(await draft.EvaluateAsync<bool>("input => input === originalDraft && input.selectionStart === 0 && input.selectionEnd === 1"));

        await ClickWithoutFocusAsync("Restore source");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(draft).ToBeFocusedAsync();
        await draft.FillAsync("Coastal waves");
        await Expect(error).ToHaveCountAsync(0);
        await Button("Save scene").ClickAsync();
        await Expect(Page.GetByText("Saved Coastal waves", new() { Exact = true })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = "Plain package page" }).ClickAsync();
        await Expect(edit).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("() => sceneContexts.length === 3 && sceneContexts.every(gl => gl.isContextLost())");
        AssertNoUnexpectedBrowserErrors();
    }

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private Task ClickWithoutFocusAsync(string name) => Button(name).EvaluateAsync("button => button.click()");

    private static async Task ExpectMovingPatternAsync(ILocator edit, ILocator review, ILocator producer)
    {
        var firstEdit = await edit.ScreenshotAsync();
        var firstReview = await review.ScreenshotAsync();
        await producer.EvaluateAsync("""
            canvas => new Promise((resolve, reject) => {
                let pending = 8;
                const onFrame = () => {
                    if (--pending > 0) return;
                    canvas.removeEventListener('bzs-optical-frame', onFrame);
                    clearTimeout(timeout);
                    resolve();
                };
                const timeout = setTimeout(() => {
                    canvas.removeEventListener('bzs-optical-frame', onFrame);
                    reject(new Error('The source did not publish eight optical frames.'));
                }, 10000);
                canvas.addEventListener('bzs-optical-frame', onFrame);
            })
            """);
        var nextEdit = await edit.ScreenshotAsync();
        var nextReview = await review.ScreenshotAsync();
        Assert.False(firstEdit.AsSpan().SequenceEqual(nextEdit));
        Assert.False(firstReview.AsSpan().SequenceEqual(nextReview));
    }

    private sealed class CombinedPackageFactAttribute : FactAttribute
    {
        public CombinedPackageFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION") != "combined")
            {
                Skip = "Run with the combined Effects package consumer.";
            }
        }
    }
}
