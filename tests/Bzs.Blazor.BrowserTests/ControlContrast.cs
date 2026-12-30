using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

internal static class ControlContrast
{
    internal static Task<int> BackgroundOpacityPercentAsync(ILocator control) => control.EvaluateAsync<int>("""
        async element => {
            await Promise.all(element.getAnimations().map(animation => animation.finished.catch(() => {})));
            const context = document.createElement('canvas').getContext('2d');
            context.fillStyle = getComputedStyle(element).backgroundColor;
            context.fillRect(0, 0, 1, 1);
            const alpha = context.getImageData(0, 0, 1, 1).data[3];
            return Math.round(alpha * 100 / 255);
        }
        """);

    internal static async Task AssertFocusAsync(ILocator control)
    {
        await Assertions.Expect(control).ToBeFocusedAsync();
        await Assertions.Expect(control).ToHaveCSSAsync("outline-style", "solid");
        await Assertions.Expect(control).ToHaveCSSAsync("outline-width", "2px");
        await control.ScrollIntoViewIfNeededAsync();
        var box = (await control.BoundingBoxAsync())!;
        var pad = 6f;
        var viewport = control.Page.ViewportSize!;
        var clipX = Math.Max(0f, MathF.Floor(box.X - pad));
        var clipY = Math.Max(0f, MathF.Floor(box.Y - pad));
        var clipW = Math.Min(viewport.Width - clipX, MathF.Ceiling(box.Width + pad * 2));
        var clipH = Math.Min(viewport.Height - clipY, MathF.Ceiling(box.Height + pad * 2));
        var options = new PageScreenshotOptions
        {
            Clip = new() { X = clipX, Y = clipY, Width = clipW, Height = clipH },
            Animations = ScreenshotAnimations.Disabled,
            Scale = ScreenshotScale.Css,
        };
        var image = PngScreenshot.Load(await control.Page.ScreenshotAsync(options));
        var originalStyle = await control.GetAttributeAsync("style");
        byte[] background;
        try
        {
            await control.EvaluateAsync("""
                el => {
                    el.style.setProperty('transition', 'none', 'important');
                    el.style.setProperty('outline', 'none', 'important');
                    el.style.setProperty('box-shadow', 'none', 'important');
                }
                """);
            background = await control.Page.ScreenshotAsync(options);
        }
        finally
        {
            await control.EvaluateAsync("""
                (el, style) => {
                    if (style === null) el.removeAttribute('style');
                    else el.style.cssText = style;
                }
                """, originalStyle);
        }
        var backing = PngScreenshot.Load(background);
        Assert.Equal((image.Width, image.Height), (backing.Width, backing.Height));

        var bandHeight = Math.Min(10, image.Height / 2);
        var topVisible = 0;
        var bottomVisible = 0;
        for (var x = 0; x < image.Width; x++)
        {
            for (var y = 0; y < bandHeight; y++)
            {
                if (Between(image[x, y], backing[x, y]) >= 3)
                {
                    topVisible++;
                }
                var by = image.Height - 1 - y;
                if (Between(image[x, by], backing[x, by]) >= 3)
                {
                    bottomVisible++;
                }
            }
        }
        Assert.True(topVisible >= 5, $"Only {topVisible} top focus-ring pixels reached 3:1 contrast.");
        Assert.True(bottomVisible >= 5, $"Only {bottomVisible} bottom focus-ring pixels reached 3:1 contrast.");
    }

    internal static async Task AssertCornerAsync(ILocator control, bool topLeft, ScreenshotPixel? outside = null)
    {
        // Compare the same pixels with the shadow layer hidden so a glyph, a
        // resize grip or a validation border can't be mistaken for the cue.
        var options = new LocatorScreenshotOptions
        {
            Animations = ScreenshotAnimations.Disabled,
            Scale = ScreenshotScale.Css,
        };
        var image = PngScreenshot.Load(await control.ScreenshotAsync(options));
        var originalStyle = await control.GetAttributeAsync("style");
        byte[] background;
        try
        {
            await control.EvaluateAsync("""
                el => {
                    el.style.setProperty('transition', 'none', 'important');
                    el.style.setProperty('box-shadow', 'none', 'important');
                }
                """);
            background = await control.ScreenshotAsync(options);
        }
        finally
        {
            await control.EvaluateAsync("""
                (el, style) => {
                    if (style === null) el.removeAttribute('style');
                    else el.style.cssText = style;
                }
                """, originalStyle);
        }
        var backing = PngScreenshot.Load(background);
        Assert.Equal((image.Width, image.Height), (backing.Width, backing.Height));

        var visible = 0;
        for (var dx = 0; dx < 14; dx++)
        {
            for (var dy = 0; dy < 14; dy++)
            {
                var x = topLeft ? dx : image.Width - 1 - dx;
                var y = topLeft ? dy : image.Height - 1 - dy;
                var corner = image[x, y];
                if (Between(corner, backing[x, y]) >= 3 && (outside is null || Between(corner, outside.Value) >= 3))
                {
                    visible++;
                }
            }
        }
        Assert.True(visible >= 5, $"Only {visible} corner pixels reached 3:1 contrast.");

        // A full-width strip across the bottom must not return.
        for (var y = image.Height - 4; y < image.Height; y++)
        {
            var changed = Enumerable.Range(image.Width / 4, image.Width / 2)
                .Count(x => Between(image[x, y], backing[x, y]) >= 3);
            Assert.True(changed < image.Width / 4, "A high-contrast lower stroke was visible.");
        }
    }

    internal static double Between(ScreenshotPixel first, ScreenshotPixel second)
    {
        static double Channel(byte value)
        {
            var rgb = value / 255d;
            return rgb <= .04045 ? rgb / 12.92 : Math.Pow((rgb + .055) / 1.055, 2.4);
        }

        static double Luminance(ScreenshotPixel pixel) =>
            .2126 * Channel(pixel.R) + .7152 * Channel(pixel.G) + .0722 * Channel(pixel.B);

        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }
}
