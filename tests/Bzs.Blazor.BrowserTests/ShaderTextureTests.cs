using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ShaderEffectsPackageSmokeTests
{
    [CombinedPackageFact]
    public async Task TexturedGeometryRotatesReleasesReplacedTexturesAndRecoversAfterNavigation()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync("""
            window.retiredSceneTextures = 0;
            const deleteTexture = WebGL2RenderingContext.prototype.deleteTexture;
            WebGL2RenderingContext.prototype.deleteTexture = function(texture) {
                if (this.canvas.parentElement?.id === 'texture-view' && texture) window.retiredSceneTextures++;
                return deleteTexture.call(this, texture);
            };
            """);
        await OpenAsync("shader-texture-smoke");
        var module = Page.WaitForResponseAsync(response =>
            new Uri(response.Url).AbsolutePath.Contains(GraphicsAssetPath + "BzsTextureScene", StringComparison.Ordinal));
        await Button("Add shader").ClickAsync();
        var view = Page.Locator("#texture-view canvas");
        await Expect(view).ToBeVisibleAsync(new() { Timeout = 5000 });
        Assert.True((await module).Ok);

        var animated = await SnapshotAsync(view);
        await SceneFramesAsync(20);
        var later = await SnapshotAsync(view);
        Assert.False(animated.AsSpan().SequenceEqual(later));

        await Page.GetByRole(AriaRole.Checkbox, new() { Name = "Animate texture" }).UncheckAsync();
        await SceneFramesAsync(5);
        var original = await SnapshotAsync(view);
        await Button("Rotate view").ClickAsync();
        await SceneFramesAsync(5);
        var rotated = await SnapshotAsync(view);
        Assert.False(original.SequenceEqual(rotated));

        var shape = CubeSize(rotated);
        Assert.True(shape.Width > 60 && shape.Height > 60);
        var originalWidth = await view.EvaluateAsync<int>("canvas => canvas.width");
        await Page.SetViewportSizeAsync(740, 840);
        await Page.WaitForFunctionAsync("""
            width => {
                const canvas = document.querySelector('#texture-view canvas');
                return canvas.width > 0 && canvas.width < width;
            }
            """, originalWidth);
        var resized = CubeSize(await SnapshotAsync(view));
        Assert.InRange(resized.Width, shape.Width - 3, shape.Width + 3);
        Assert.InRange(resized.Height, shape.Height - 3, shape.Height + 3);

        await Button("Replace texture").ClickAsync();
        await Expect(Page.Locator("#texture-source-first")).ToBeVisibleAsync();
        await Expect(view).ToBeVisibleAsync();
        var warm = await SnapshotAsync(view);
        var warmCenter = CenterColor(warm);
        Assert.True(warmCenter.R > warmCenter.B);
        var bounds = (await view.BoundingBoxAsync())!;
        await Page.Mouse.MoveAsync(bounds.X + bounds.Width * .47f, bounds.Y + bounds.Height * .7f);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(bounds.X + bounds.Width * .55f, bounds.Y + bounds.Height * .62f, new() { Steps = 4 });
        await Page.Mouse.UpAsync();
        await SceneFramesAsync(3);
        var dragged = await SnapshotAsync(view);
        Assert.False(warm.AsSpan().SequenceEqual(dragged));

        var deleted = await Page.EvaluateAsync<int>("window.retiredSceneTextures");
        await Button("Replace texture").ClickAsync();
        await Page.WaitForFunctionAsync("count => window.retiredSceneTextures > count", deleted);
        await Expect(Page.Locator("#texture-source-second")).ToBeVisibleAsync();
        await Expect(view).ToBeVisibleAsync();
        var replaced = await SnapshotAsync(view);
        Assert.False(dragged.AsSpan().SequenceEqual(replaced));
        var coolCenter = CenterColor(replaced);
        Assert.True(coolCenter.B > coolCenter.R);

        await using var gl = await view.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");
        await gl.EvaluateAsync("gl => gl.getExtension('WEBGL_lose_context').loseContext()");
        await Expect(Page.GetByText("Static texture alternative")).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Link, new() { Name = "Plain package page" }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Static SSR package smoke" })).ToBeVisibleAsync();
        await Page.GoBackAsync();
        await Button("Add shader").ClickAsync();
        await Expect(view).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors();
    }

    private static async Task<byte[]> SnapshotAsync(ILocator canvas)
    {
        var data = await canvas.EvaluateAsync<string>("canvas => canvas.toDataURL()");
        return Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]);
    }

    private static (int Width, int Height) CubeSize(byte[] png)
    {
        var image = PngScreenshot.Load(png);
        var background = image[5, image.Height / 2];
        var left = image.Width;
        var right = 0;
        var top = image.Height;
        var bottom = 0;
        for (var y = 2; y < image.Height - 2; y++)
        {
            var row = image.GetRowSpan(y);
            for (var x = 2; x < row.Length - 2; x++)
            {
                var color = row[x];
                if (Math.Abs(color.R - background.R) + Math.Abs(color.G - background.G) + Math.Abs(color.B - background.B) < 18) continue;
                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        }
        return (right - left + 1, bottom - top + 1);
    }

    private static ScreenshotPixel CenterColor(byte[] png)
    {
        var image = PngScreenshot.Load(png);
        return image[image.Width / 2, image.Height / 2];
    }
}
