using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceEffectsTests
{
    [Theory]
    [InlineData("shader-surface", "Shader surface", "Use an aurora", "Gradient", "Aurora",
        "Sky shader", "Light intensity", "Intensity · 80%", "The shader uses a blue and teal sky palette.")]
    [InlineData("texture-scene", "Texture scene", "Use a fixed camera", "Drag to rotate", "Fixed camera",
        "Textured cube", "Horizontal rotation", "Rotation · 25°", "The scene shows a cube with a patterned texture.")]
    [InlineData("lens-surface", "Lens surface", "Remove the canvas source", "Local gradient", "Source removed",
        "Dispersion lens", "Lens strength", "Strength · 60%", "The lens surface needs a local canvas and WebGL 2.")]
    public async Task GraphicsSettingsKeepTheirValuesWithoutWebGl(
        string slug, string title, string setting, string initialMode, string changedMode,
        string graphicsName, string sliderName, string result, string fallback)
    {
        BeginBrowserGateTest();
        await DisableWebGlAsync();
        var preview = await OpenAsync(server.Urls, slug, title);
        await Expect(preview.GetByText(initialMode, new() { Exact = true })).ToBeVisibleAsync();
        var graphic = preview.GetByRole(AriaRole.Group, new() { Name = graphicsName });
        await graphic.ScrollIntoViewIfNeededAsync();
        await Expect(graphic.GetByRole(AriaRole.Status))
            .ToHaveTextAsync("WebGL 2 is unavailable. The static alternative is shown.");
        await Expect(graphic.GetByText(fallback, new() { Exact = true })).ToBeVisibleAsync();

        var slider = preview.GetByRole(AriaRole.Slider, new() { Name = sliderName });
        await slider.PressAsync("ArrowRight");
        await Expect(preview.GetByText(result, new() { Exact = true })).ToBeVisibleAsync();

        await SetAlternateAsync(setting);
        await Expect(preview.GetByText(changedMode, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(graphic.GetByText(fallback, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(preview.GetByText(result, new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors(slug + " reference fallback");
    }

    [Fact]
    public async Task ParticlesKeepTheEditableLabelWhenRenderingIsUnavailable()
    {
        BeginBrowserGateTest();
        await DisableWebGlAsync();
        var preview = await OpenAsync(server.Urls, "particle-surface", "Particle surface");
        await Expect(preview.GetByText("Star field", new() { Exact = true })).ToBeVisibleAsync();
        var scene = preview.GetByRole(AriaRole.Group, new() { Name = "Particle pattern" });
        await scene.ScrollIntoViewIfNeededAsync();
        await Expect(scene.GetByRole(AriaRole.Status))
            .ToHaveTextAsync("WebGL 2 is unavailable. The static alternative is shown.");
        var label = preview.GetByRole(AriaRole.Textbox, new() { Name = "Particle text" });
        await label.FillAsync("Comet");
        await SetAlternateAsync("Shape particles into text");
        await Expect(preview.GetByText("Text particles", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(preview.GetByText("Comet", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(preview.GetByText("A static caption substitutes for the particle scene.")).ToBeVisibleAsync();
        await label.FillAsync("Nebula");
        await Expect(preview.GetByText("Nebula", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("particle surface reference fallback");
    }

    private Task DisableWebGlAsync() => Page.AddInitScriptAsync(
        """
        const getContext = HTMLCanvasElement.prototype.getContext;
        HTMLCanvasElement.prototype.getContext = function (type, ...options) {
            return type === "webgl2" ? null : getContext.call(this, type, ...options);
        };
        """);
}
