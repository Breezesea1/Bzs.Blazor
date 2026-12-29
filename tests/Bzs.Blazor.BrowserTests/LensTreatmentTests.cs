using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class LensEffectsPackageSmokeTests
{
    [CombinedPackageFact]
    public async Task LensTreatmentsUseTheSourceAndPreserveForegroundAcrossThemeAndFallback()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(new Uri(BaseUri, "lens-treatment-smoke").AbsoluteUri);
        await Expect(Button("Remove source")).ToBeEnabledAsync(new() { Timeout = 8_000 });
        var preview = Page.GetByRole(AriaRole.Region, new() { Name = "Lens preview" });
        var canvas = preview.Locator("canvas");
        var fallback = preview.GetByText("Static lens illustration");
        var draft = preview.GetByRole(AriaRole.Textbox, new() { Name = "Lens caption" });
        await Expect(canvas).ToBeVisibleAsync();
        var before = await CanvasImageAsync(canvas);
        var images = new HashSet<string> { before };
        var treatment = Page.GetByRole(AriaRole.Combobox, new() { Name = "Treatment" });
        foreach (var preset in new[] { "Lens", "Dispersion", "Reflection", "Metallic", "LiquidGlass" })
        {
            await treatment.SelectOptionAsync(preset);
            await ExpectCanvasChangeAsync(canvas, before);
            before = await CanvasImageAsync(canvas);
            images.Add(before);
        }
        Assert.Equal(5, images.Count);

        await Page.GetByRole(AriaRole.Slider, new() { Name = "Strength" }).FillAsync("0.2");
        await ExpectCanvasChangeAsync(canvas, before);
        before = await CanvasImageAsync(canvas);
        await Page.GetByRole(AriaRole.Slider, new() { Name = "Light horizontal" }).FillAsync("0.9");
        await ExpectCanvasChangeAsync(canvas, before);

        await draft.FillAsync("A caption with focus");
        var foreground = preview.GetByRole(AriaRole.Group, new() { Name = "Lens controls" });
        await draft.PressAsync("End");
        await AssertForegroundContrastAsync(foreground, draft);
        var lightText = await foreground.EvaluateAsync<string>("element => getComputedStyle(element).color");
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Dark theme" }).CheckAsync();
        await Expect(foreground).Not.ToHaveCSSAsync("color", lightText);
        await draft.PressAsync("End");
        await Expect(draft).ToBeFocusedAsync();
        await AssertForegroundContrastAsync(foreground, draft);

        var still = await CanvasImageAsync(canvas);
        var animate = Page.GetByRole(AriaRole.Checkbox, new() { Name = "Animate highlight" });
        await animate.EvaluateAsync("input => input.click()");
        await ExpectCanvasChangeAsync(canvas, still);
        await animate.EvaluateAsync("input => input.click()");

        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Allow motion" }).EvaluateAsync("input => input.click()");
        await Expect(fallback).ToBeVisibleAsync();
        await Expect(canvas).ToBeHiddenAsync();
        Assert.True(await CreativeSurfaceContrast.MeasureAsync(preview, "p") >= 4.5);
        await Expect(draft).ToBeFocusedAsync();
        await Expect(draft).ToHaveValueAsync("A caption with focus");
        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Allow motion" }).EvaluateAsync("input => input.click()");
        await Expect(canvas).ToBeVisibleAsync();
        await ClickWithoutFocusAsync("Remove source");
        await Expect(fallback).ToBeVisibleAsync();
        await Expect(draft).ToBeFocusedAsync();
        await ClickWithoutFocusAsync("Restore source");
        await Expect(canvas).ToBeVisibleAsync();
        await Expect(draft).ToHaveValueAsync("A caption with focus");

        await using var context = await canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
        await Button("Remove lens").ClickAsync();
        await Expect(preview).ToHaveCountAsync(0);
        Assert.True(await context.EvaluateAsync<bool>("graphics => graphics.isContextLost()"));
        AssertNoUnexpectedBrowserErrors();
    }

    private static Task<string> CanvasImageAsync(ILocator canvas) => canvas.EvaluateAsync<string>("canvas => canvas.toDataURL()");

    private async Task AssertForegroundContrastAsync(ILocator foreground, ILocator draft)
    {
        await Expect(draft).ToHaveCSSAsync("outline-style", "solid");
        var text = await CreativeSurfaceContrast.MeasureAsync(foreground, "label");
        var ring = await CreativeSurfaceContrast.MeasureAsync(foreground, "input", "outlineColor");
        Assert.True(text >= 4.5, $"Foreground text contrast was {text:F2}:1.");
        Assert.True(ring >= 3, $"Focus ring contrast was {ring:F2}:1.");
    }

    private static async Task ExpectCanvasChangeAsync(ILocator canvas, string before)
    {
        await canvas.EvaluateAsync("""
            (canvas, before) => new Promise((resolve, reject) => {
                const timeout = setTimeout(() => {
                    cancelAnimationFrame(frame);
                    reject(new Error('Canvas did not repaint.'));
                }, 10000);
                let frame;
                const check = () => {
                    if (canvas.width && canvas.toDataURL() !== before) {
                        clearTimeout(timeout);
                        resolve();
                    } else {
                        frame = requestAnimationFrame(check);
                    }
                };
                check();
            })
            """, before);
    }
}

internal static class CreativeSurfaceContrast
{
    internal static Task<double> MeasureAsync(ILocator surface, string selector, string ink = "color") =>
        surface.EvaluateAsync<double>("""
            (element, [selector, ink]) => {
                const context = document.createElement('canvas').getContext('2d');
                function luminance(color) {
                    context.clearRect(0, 0, 1, 1);
                    context.fillStyle = color;
                    context.fillRect(0, 0, 1, 1);
                    const [r, g, b] = [...context.getImageData(0, 0, 1, 1).data].slice(0, 3).map(value => {
                        const channel = value / 255;
                        return channel <= .04045 ? channel / 12.92 : ((channel + .055) / 1.055) ** 2.4;
                    });
                    return .2126 * r + .7152 * g + .0722 * b;
                }
                const background = luminance(getComputedStyle(element).backgroundColor);
                const value = luminance(getComputedStyle(element.querySelector(selector))[ink]);
                return (Math.max(background, value) + .05) / (Math.min(background, value) + .05);
            }
            """, new[] { selector, ink });
}
