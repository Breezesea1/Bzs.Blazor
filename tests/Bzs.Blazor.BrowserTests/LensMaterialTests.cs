using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class LensMaterialTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData("Light", "#eeeef1")]
    [InlineData("Dark", "#101016")]
    public async Task LiquidGlassBendsDetailFromTheLocalSource(string theme, string background)
    {
        var lens = await OpenLensAsync(theme);
        await lens.EvaluateAsync("""
            (lens, background) => {
                const source = document.createElement('canvas');
                source.id = 'lens-material-test-source';
                source.hidden = true;
                source.width = 800;
                source.height = 450;
                const ctx = source.getContext('2d');
                ctx.fillStyle = background;
                ctx.fillRect(0, 0, 800, 450);
                ctx.fillStyle = '#14adab';
                ctx.fillRect(496, 0, 8, 450);
                lens.after(source);
                lens.dataset.lensSource = source.id;
                lens.dataset.animate = 'false';
            }
            """, background);

        var original = await MeasureMarkerAsync(lens, "0");
        var refracted = await MeasureMarkerAsync(lens, "0.9");

        Assert.InRange(original[0], .62, .63);
        Assert.InRange(original[1], .62, .63);
        Assert.True(refracted[0] - original[0] >= .075,
            $"Expected visible refraction at the center. The line moved from {original[0]:F3} to {refracted[0]:F3}.");
        Assert.InRange(refracted[1], .62, .63);
        AssertNoUnexpectedBrowserErrors("liquid glass with a controlled local source");
    }

    [Fact]
    public async Task LensRecoversWhenTheProducerPublishesDuringWebGlRestoration()
    {
        var lens = await OpenLensAsync("Light");
        var canvas = lens.Locator("canvas");
        await using var source = await lens.EvaluateHandleAsync("""
            lens => {
                const source = document.createElement('canvas');
                source.id = 'lens-restoring-webgl-source';
                source.hidden = true;
                const gl = source.getContext('webgl2', { preserveDrawingBuffer: false });
                const publish = color => {
                    gl.clearColor(...color, 1);
                    gl.clear(gl.COLOR_BUFFER_BIT);
                    source.dispatchEvent(new Event('bzs-optical-frame'));
                };
                source.addEventListener('webglcontextlost', event => event.preventDefault());
                source.addEventListener('webglcontextrestored', () => publish([0, 0, 1]));
                lens.after(source);
                lens.dataset.animate = 'false';
                lens.dataset.lensSource = source.id;
                return { gl, publish };
            }
            """);
        await canvas.EvaluateAsync("""
            (canvas, source) => new Promise((resolve, reject) => {
                const timeout = setTimeout(() => reject(new Error('Lens missed the initial source frame.')), 5000);
                requestAnimationFrame(() => {
                    canvas.addEventListener('bzs-optical-frame', () => {
                        clearTimeout(timeout);
                        resolve();
                    }, { once: true });
                    source.publish([1, 0, 0]);
                });
            })
            """, source);
        Assert.Equal(new[] { 255, 0, 0, 255 }, await ReadCornerAsync(canvas));
        await using var extension = await source.EvaluateHandleAsync("source => source.gl.getExtension('WEBGL_lose_context')");
        await extension.EvaluateAsync("extension => extension.loseContext()");
        await Expect(canvas).ToBeHiddenAsync();
        await extension.EvaluateAsync("extension => extension.restoreContext()");
        await Expect(canvas).ToBeVisibleAsync(new() { Timeout = 5_000 });
        Assert.Equal(new[] { 0, 0, 255, 255 }, await ReadCornerAsync(canvas));
        AssertNoUnexpectedBrowserErrors("loss and republication from a static optical producer");
    }

    private async Task<ILocator> OpenLensAsync(string theme)
    {
        BeginBrowserGateTest();
        var url = new Uri(new Uri(server.Urls.Root()), "labs/effects?culture=en-US");
        await Page.GotoAsync(url.AbsoluteUri);
        var lab = Page.GetByRole(AriaRole.Region, new() { Name = "Graphics comparison" });
        await lab.GetByRole(AriaRole.Combobox, new() { Name = "Comparison theme" }).SelectOptionAsync(theme);
        await lab.GetByRole(AriaRole.Button, new() { Name = "Start comparison" }).ClickAsync();
        var lens = lab.Locator("[data-comparison-target]");
        await lens.ScrollIntoViewIfNeededAsync();
        await Expect(lens.Locator("canvas")).ToBeVisibleAsync();
        return lens;
    }

    private static Task<int[]> ReadCornerAsync(ILocator canvas) => canvas.EvaluateAsync<int[]>("""
        canvas => {
            const gl = canvas.getContext('webgl2');
            const pixel = new Uint8Array(4);
            gl.readPixels(3, 3, 1, 1, gl.RGBA, gl.UNSIGNED_BYTE, pixel);
            return Array.from(pixel);
        }
        """);

    private static Task<double[]> MeasureMarkerAsync(ILocator lens, string strength) =>
        lens.EvaluateAsync<double[]>("""
            (lens, strength) => new Promise((resolve, reject) => {
                const canvas = lens.querySelector('canvas');
                const timeout = setTimeout(() => {
                    canvas.removeEventListener('bzs-optical-frame', measure);
                    reject(new Error('Lens did not render the controlled source.'));
                }, 5000);
                function measure() {
                    clearTimeout(timeout);
                    const copy = document.createElement('canvas');
                    copy.width = canvas.width;
                    copy.height = canvas.height;
                    const ctx = copy.getContext('2d');
                    ctx.drawImage(canvas, 0, 0);
                    resolve([.5, .04].map(row => {
                        const data = ctx.getImageData(0, Math.floor(row * copy.height), copy.width, 1).data;
                        let weightedX = 0, signal = 0;
                        for (let x = 0; x < copy.width; x++) {
                            const teal = Math.max(0, data[4 * x + 1] - data[4 * x] - 60);
                            weightedX += (x + .5) * teal;
                            signal += teal;
                        }
                        return signal > 0 ? weightedX / (copy.width * signal) : -1;
                    }));
                }
                canvas.addEventListener('bzs-optical-frame', measure, { once: true });
                lens.dataset.intensity = strength;
            })
            """, strength);
}
