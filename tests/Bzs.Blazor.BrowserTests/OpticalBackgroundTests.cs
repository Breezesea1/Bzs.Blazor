using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class OpticalBackgroundTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task PatternMovesAtTheGlassEdgeAndTheCenterStaysAligned()
    {
        BeginBrowserGateTest();
        await OpenAsync();
        var panel = Page.GetByTestId("optical-edit-panel");
        await panel.ScrollIntoViewIfNeededAsync();
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none");
        var optical = await CaptureAsync(panel);

        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Glass quality" }).SelectOptionAsync("advanced");
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");

        // Remove the blur briefly to capture the same pattern before displacement.
        await panel.EvaluateAsync("panel => panel.style.backdropFilter = 'none'");
        var reference = await CaptureAsync(panel);
        await panel.EvaluateAsync("panel => panel.style.removeProperty('backdrop-filter')");
        var edgeShift = Enumerable.Range(-18, 37).MaxBy(offset => Correlation(optical, reference, 8, offset));
        var centerShift = Enumerable.Range(-18, 37).MaxBy(offset => Correlation(optical, reference, 28, offset));
        Assert.InRange(Math.Abs(edgeShift), 3, 15);
        Assert.InRange(centerShift, -1, 1);

        // The same bevel grazes the viewer more at the edge than on the flat face.
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Background source" }).SelectOptionAsync("gradient");
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Glass quality" }).SelectOptionAsync("optical");
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none");
        var gradient = await CaptureAsync(panel);
        // Allow a fractional screenshot origin, but keep the highlight within
        // the first CSS pixel even on a panel with a wide refraction zone.
        double RedAt(int y) => gradient.Skip(44).Take(80).Average(p => p[y]);
        var edgeReflection = Math.Max(RedAt(0), RedAt(1));
        var faceReflection = RedAt(28);
        Assert.True(edgeReflection > faceReflection + 5, $"Bevel {edgeReflection:F1}, face {faceReflection:F1}");
        var innerReflection = Enumerable.Range(2, 7).Max(RedAt);
        Assert.True(edgeReflection > innerReflection + 5, $"Edge {edgeReflection:F1}, inner band {innerReflection:F1}");

        var draft = panel.GetByRole(AriaRole.Textbox, new() { Name = "Draft" });
        await draft.FillAsync("Revised draft");
        await draft.PressAsync("Control+a");
        Assert.Equal("Revised draft", await draft.EvaluateAsync<string>(
            "input => input.value.slice(input.selectionStart, input.selectionEnd)"));
    }

    [Fact]
    public async Task UnavailableGraphicsAndMissingSourceLeaveTheLocalizedEditorUsable()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync(
            """
            const getContext = HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext = function (type, ...args) {
                return type.startsWith('webgl') ? null : getContext.call(this, type, ...args);
            };
            """);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.ThemeFoundation, DemoDestinationUrls.Chinese));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "光学背景", Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("theme-foundation-theme").GetByRole(AriaRole.Status))
            .ToHaveTextAsync("交互运行时已就绪");
        var panel = Page.GetByTestId("optical-edit-panel");
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        var draft = panel.GetByRole(AriaRole.Textbox, new() { Name = "草稿" });
        await draft.FillAsync("项目草稿");
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "背景来源" }).SelectOptionAsync("none");
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await draft.PressAsync("End");
        await draft.PressAsync("!");
        await Expect(draft).ToHaveValueAsync("项目草稿!");
        AssertNoUnexpectedBrowserErrors();
    }

    private async Task OpenAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.ThemeFoundation, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Optical backgrounds" })).ToBeVisibleAsync(new() { Timeout = 5_000 });
        await Expect(Page.GetByTestId("optical-edit-panel")).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 8_000 });
    }

    private static async Task<int[][]> CaptureAsync(ILocator panel)
    {
        var image = PngScreenshot.Load(await panel.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        return Enumerable.Range(0, image.Width)
            .Select(x => Enumerable.Range(0, 32).Select(y => (int)image[x, y].R).ToArray()).ToArray();
    }

    private static double Correlation(int[][] pixels, int[][] reference, int y, int offset)
    {
        var row = pixels.Skip(44).Take(pixels.Length - 88).Select((_, index) => index + 44).ToArray();
        var meanA = row.Average(x => pixels[x][y]);
        var meanB = row.Average(x => reference[x + offset][y]);
        return row.Sum(x => (pixels[x][y] - meanA) * (reference[x + offset][y] - meanB));
    }
}
