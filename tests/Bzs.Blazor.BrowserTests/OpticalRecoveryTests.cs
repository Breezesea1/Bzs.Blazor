using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class OpticalRecoveryTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task ReplacingTheSourceAfterTemporaryGraphicsUnavailabilityRecoversBothPanels()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync(GraphicsProbe + "\nopticalProbe.denyNext = true;");
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.ThemeFoundation, DemoDestinationUrls.English));
        var source = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background source" });
        await Expect(source).ToBeEnabledAsync();
        await Page.WaitForFunctionAsync("() => opticalProbe.requests > 0");
        var edit = Page.GetByTestId("optical-edit-panel");
        var review = Page.GetByTestId("optical-review-panel");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");

        var draft = edit.GetByRole(AriaRole.Textbox, new() { Name = "Draft" });
        await draft.FillAsync("Unsubmitted edit");
        await draft.EvaluateAsync("input => { input.setSelectionRange(0, 11); window.originalDraft = input; }");
        await Page.SetViewportSizeAsync(920, 760);
        await Page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
        Assert.Equal(1, await Page.EvaluateAsync<int>("() => opticalProbe.requests"));

        await SelectWithoutFocusAsync(source, "gradient");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 5_000 });
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "none");
        Assert.Equal(new[] { 2, 1 }, await Page.EvaluateAsync<int[]>(
            "() => [opticalProbe.requests, opticalProbe.contexts.length]"));
        await AssertDraftAsync(draft);
    }

    [Fact]
    public async Task LivePanelsShareFramesAndRecoverWithoutInterruptingTheEdit()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync(GraphicsProbe);
        await OpenAsync();
        var source = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background source" });
        await source.SelectOptionAsync("canvas", new() { Timeout = 3_000 });
        var producer = Page.Locator("#optical-demo-source");
        await Expect(producer).ToHaveCountAsync(1);
        var edit = Page.GetByTestId("optical-edit-panel");
        var review = Page.GetByTestId("optical-review-panel");
        var draft = edit.GetByRole(AriaRole.Textbox, new() { Name = "Draft" });
        await draft.FillAsync("Unsubmitted edit");
        await draft.EvaluateAsync("input => { input.setSelectionRange(0, 11); window.originalDraft = input; }");

        await PublishColorAsync(producer, "#0000ff");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "none");
        var blueEdit = await ReadPixelAsync(edit);
        var blueReview = await ReadPixelAsync(review);
        await PublishColorAsync(producer, "#ff0000");
        var redEdit = await ReadPixelAsync(edit);
        var redReview = await ReadPixelAsync(review);
        Assert.True(redEdit.R - blueEdit.R > 50 && redReview.R - blueReview.R > 50);
        Assert.True(blueEdit.B - redEdit.B > 50 && blueReview.B - redReview.B > 50);
        var idle = await Page.EvaluateAsync<int[]>(
            """
            async () => {
                const before = opticalProbe.draws;
                for (let i = 0; i < 5; i++) await new Promise(requestAnimationFrame);
                return [opticalProbe.contexts.length, opticalProbe.draws - before];
            }
            """);
        Assert.Equal(new[] { 1, 0 }, idle);

        await Page.SetViewportSizeAsync(920, 760);
        Assert.True((await ReadPixelAsync(edit)).R - blueEdit.R > 50);
        Assert.True((await ReadPixelAsync(review)).R - blueReview.R > 50);

        var lossSupported = await Page.EvaluateAsync<bool>(
            """
            () => {
                window.opticalLoss = opticalProbe.contexts[0].getExtension('WEBGL_lose_context');
                opticalLoss?.loseContext();
                return !!opticalLoss;
            }
            """);
        if (lossSupported)
        {
            await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
            await AssertDraftAsync(draft);
            await Page.EvaluateAsync("() => opticalLoss.restoreContext()");
            await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
            Assert.True((await ReadPixelAsync(review)).R - blueReview.R > 50);
        }
        output.WriteLine($"{Browser.BrowserType.Name}: renderer context loss and restoration {(lossSupported ? "verified" : "require manual reproduction")}");

        await producer.EvaluateAsync("canvas => { window.opticalProducer = canvas; window.producerNext = canvas.nextSibling; canvas.remove(); }");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await AssertDraftAsync(draft);
        await Page.EvaluateAsync("() => producerNext.parentNode.insertBefore(opticalProducer, producerNext)");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await SelectWithoutFocusAsync(source, "none");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await SelectWithoutFocusAsync(source, "gradient");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await AssertDraftAsync(draft);

        await Page.GetByRole(AriaRole.Link, new() { Name = "Foundation components", Exact = true }).ClickAsync();
        await Expect(edit).ToHaveCountAsync(0);
        if (lossSupported)
        {
            await Page.WaitForFunctionAsync("() => opticalProbe.contexts.length === 1 && opticalProbe.contexts[0].isContextLost()");
        }
    }

    [Fact]
    public async Task BothPanelsRecoverWhenTheProducerPublishesOnlyDuringRestoration()
    {
        BeginBrowserGateTest();
        await OpenAsync();
        var source = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background source" });
        var edit = Page.GetByTestId("optical-edit-panel");
        var review = Page.GetByTestId("optical-review-panel");
        await SelectWithoutFocusAsync(source, "none");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Page.Locator("#optical-demo-source").EvaluateAsync(
            """
            current => {
                const canvas = document.createElement('canvas');
                canvas.id = current.id;
                canvas.width = current.width;
                canvas.height = current.height;
                canvas.hidden = true;
                const gl = canvas.getContext('webgl', { preserveDrawingBuffer: false });
                const extension = gl.getExtension('WEBGL_lose_context');
                if (!extension) throw new Error('Producer context loss is unavailable');
                window.producerGl = gl;
                window.producerLoss = extension;
                canvas.addEventListener('webglcontextlost', event => event.preventDefault());
                canvas.addEventListener('webglcontextrestored', () => {
                    gl.clearColor(0, 0, 1, 1);
                    gl.clear(gl.COLOR_BUFFER_BIT);
                    canvas.dispatchEvent(new Event('bzs-optical-frame'));
                });
                current.removeAttribute('id');
                current.after(canvas);
            }
            """);

        await SelectWithoutFocusAsync(source, "canvas");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await PublishWebGlColorAsync(1, 0, 0);
        var redEdit = await ReadPixelAsync(edit);
        var redReview = await ReadPixelAsync(review);

        await Page.EvaluateAsync("() => producerLoss.loseContext()");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Page.EvaluateAsync("() => producerLoss.restoreContext()");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 5_000 });
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "none");
        var blueEdit = await ReadPixelAsync(edit);
        var blueReview = await ReadPixelAsync(review);
        Assert.True(redEdit.R - blueEdit.R > 50 && redReview.R - blueReview.R > 50);
        Assert.True(blueEdit.B - redEdit.B > 50 && blueReview.B - redReview.B > 50);
        AssertNoUnexpectedBrowserErrors();
    }

    [Fact]
    public async Task WebGlProducerSharesItsFrameWithBothPanelsWithoutPreservingItsDrawingBuffer()
    {
        BeginBrowserGateTest();
        await OpenAsync();
        var source = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background source" });
        var edit = Page.GetByTestId("optical-edit-panel");
        var review = Page.GetByTestId("optical-review-panel");
        await source.SelectOptionAsync("none");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await source.SelectOptionAsync("canvas");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        var producer = Page.Locator("#optical-demo-source");
        await producer.EvaluateAsync(
            """
            current => {
                const replacement = document.createElement('canvas');
                replacement.id = current.id;
                replacement.width = current.width;
                replacement.height = current.height;
                replacement.hidden = true;
                current.removeAttribute('id');
                current.after(replacement);
                window.producerGl = replacement.getContext('webgl', { preserveDrawingBuffer: false });
                if (!producerGl || producerGl.getContextAttributes().preserveDrawingBuffer) throw new Error('WebGL producer unavailable');
            }
            """);
        await PublishWebGlColorAsync(0, 0, 1);
        var blueEdit = await ReadPixelAsync(edit);
        var blueReview = await ReadPixelAsync(review);
        await PublishWebGlColorAsync(1, 0, 0);
        var redEdit = await ReadPixelAsync(edit);
        var redReview = await ReadPixelAsync(review);
        Assert.True(redEdit.R - blueEdit.R > 50 && redReview.R - blueReview.R > 50,
            $"Expected red in both panels. Edit {blueEdit} → {redEdit}, review {blueReview} → {redReview}");
        Assert.True(blueEdit.B - redEdit.B > 50 && blueReview.B - redReview.B > 50,
            $"Expected blue in both panels. Edit {blueEdit} → {redEdit}, review {blueReview} → {redReview}");
        await Expect(edit).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(review).ToHaveCSSAsync("backdrop-filter", "none");
    }

    [Theory]
    [InlineData("Background details", "Background details")]
    [InlineData("Open dialog", "Optical dialog")]
    [InlineData("Open drawer", "Optical drawer")]
    public async Task OverlaysUseTheOpticalBackgroundAndStillDismissWithEscape(string triggerName, string panelName)
    {
        BeginBrowserGateTest(panelName);
        await OpenAsync();
        var trigger = Page.GetByRole(AriaRole.Button, new() { Name = triggerName, Exact = true });
        await trigger.PressAsync("Enter");
        var panel = Page.GetByRole(AriaRole.Dialog, new() { Name = panelName, Exact = true });
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(panel).ToHaveAttributeAsync("data-bzs-optical-active", "");
        await Expect(panel).ToContainTextAsync("This overlay uses the same Optical Background.");
        if (triggerName != panelName)
        {
            await Expect(panel.GetByRole(AriaRole.Button)).ToBeFocusedAsync(new() { Timeout = 5_000 });
        }
        await Page.Keyboard.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0, new() { Timeout = 5_000 });
        await Expect(trigger).ToBeFocusedAsync(new() { Timeout = 5_000 });
    }

    [Theory]
    [InlineData("dialog")]
    [InlineData("drawer")]
    public async Task NestedGlassModalStillCoversTheViewportAfterOpticalLoss(string kind)
    {
        BeginBrowserGateTest(kind);
        await OpenAsync();
        var trigger = Page.GetByRole(AriaRole.Button, new() { Name = $"Open {kind}", Exact = true });
        var panel = Page.GetByRole(AriaRole.Dialog, new() { Name = $"Optical {kind}", Exact = true });
        var source = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background source" });
        var close = panel.GetByRole(AriaRole.Button);
        await trigger.PressAsync("Enter");
        await Expect(close).ToBeFocusedAsync();
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none");
        await AssertScrimAsync();

        await SelectWithoutFocusAsync(source, "none");
        await Expect(Page.GetByTestId("optical-review-panel"))
            .ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await Expect(close).ToBeFocusedAsync();
        await AssertScrimAsync();
        await Page.Mouse.ClickAsync(8, 8);
        await Expect(panel).ToHaveCountAsync(0, new() { Timeout = 5_000 });
        await Expect(trigger).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors($"nested {kind} through fallback");

        async Task AssertScrimAsync()
        {
            var scrim = Page.Locator($"[data-bzs-backdrop='{kind}']");
            await Expect(scrim).ToBeVisibleAsync();
            var blocked = await scrim.EvaluateAsync<bool>("""
                element => {
                    const box = element.getBoundingClientRect();
                    return Math.abs(box.left) < 1 && Math.abs(box.top) < 1 &&
                        Math.abs(box.right - document.documentElement.clientWidth) < 1 &&
                        Math.abs(box.bottom - document.documentElement.clientHeight) < 1 &&
                        document.elementFromPoint(8, 8) === element;
                }
                """);
            Assert.True(blocked, "The modal backdrop must intercept clicks outside the glass card.");
        }
    }

    private async Task OpenAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.ThemeFoundation, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("optical-edit-panel")).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 8_000 });
    }

    private static Task PublishColorAsync(ILocator producer, string color) => producer.EvaluateAsync(
        """
        (canvas, color) => {
            const ctx = canvas.getContext('2d');
            ctx.fillStyle = color;
            ctx.fillRect(0, 0, canvas.width, canvas.height);
            canvas.dispatchEvent(new CustomEvent('bzs-optical-frame'));
            return new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
        }
        """, color);

    private Task PublishWebGlColorAsync(int r, int g, int b) => Page.EvaluateAsync(
        """
        async color => {
            await new Promise(requestAnimationFrame);
            producerGl.clearColor(...color, 1);
            producerGl.clear(producerGl.COLOR_BUFFER_BIT);
            producerGl.canvas.dispatchEvent(new CustomEvent('bzs-optical-frame'));
            await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
        }
        """, new[] { r, g, b });

    private static Task SelectWithoutFocusAsync(ILocator source, string value) => source.EvaluateAsync(
        "(select, value) => { select.value = value; select.dispatchEvent(new Event('change', { bubbles: true })); }", value);

    private async Task AssertDraftAsync(ILocator draft)
    {
        await Expect(draft).ToBeFocusedAsync();
        await Expect(draft).ToHaveValueAsync("Unsubmitted edit");
        Assert.True(await draft.EvaluateAsync<bool>(
            "input => input === originalDraft && input.selectionStart === 0 && input.selectionEnd === 11"));
    }

    private static async Task<ScreenshotPixel> ReadPixelAsync(ILocator panel)
    {
        var image = PngScreenshot.Load(await panel.ScreenshotAsync());
        return image[image.Width / 2, 27];
    }

    internal const string GraphicsProbe = """
        window.opticalProbe = { contexts: [], draws: 0, requests: 0, denyNext: false };
        const getContext = HTMLCanvasElement.prototype.getContext;
        HTMLCanvasElement.prototype.getContext = function (type, ...args) {
            const isWebGl = type.startsWith('webgl');
            if (isWebGl) {
                opticalProbe.requests++;
                if (opticalProbe.denyNext) {
                    opticalProbe.denyNext = false;
                    return null;
                }
            }
            const context = getContext.call(this, type, ...args);
            if (isWebGl && context && !opticalProbe.contexts.includes(context)) {
                opticalProbe.contexts.push(context);
            }
            return context;
        };
        const drawArrays = WebGLRenderingContext.prototype.drawArrays;
        WebGLRenderingContext.prototype.drawArrays = function (...args) {
            opticalProbe.draws++;
            return drawArrays.apply(this, args);
        };
        """;
}
