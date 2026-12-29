using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class EffectsLabTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task UnavailableGraphicsRecoverAndLeavingReleasesThePreview()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync("""
            window.effectsGraphicsAvailable = false;
            const getContext = HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext = function (kind, ...args) {
                if (kind === "webgl2" && this.id === "effects-lab-canvas" && !window.effectsGraphicsAvailable) return null;
                return getContext.call(this, kind, ...args);
            };
            """);
        await LoadAsync();
        var canvas = Page.Locator("#effects-lab-canvas");
        var fallback = Page.GetByText("Static background", new() { Exact = true });
        var profile = Page.GetByRole(AriaRole.Region, new() { Name = "Rendering measurements" }).GetByRole(AriaRole.Status);
        await Expect(fallback).ToBeVisibleAsync();
        await Expect(profile).ToContainTextAsync("Unsupported");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Signal studio" })).ToBeVisibleAsync();

        await Page.EvaluateAsync("window.effectsGraphicsAvailable = true");
        await Select("Background").SelectOptionAsync("Beams");
        await Expect(canvas).ToBeVisibleAsync();
        await Expect(fallback).ToBeHiddenAsync();
        await Expect(profile).ToContainTextAsync(new Regex(@"\d+(\.\d+)? frames/s"));
        await using var graphics = await canvas.EvaluateHandleAsync("canvas => canvas.getContext('webgl2')");

        await Page.GetByRole(AriaRole.Link, new() { Name = "Releases", Exact = true }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Release announcements", Exact = true })).ToBeVisibleAsync();
        await Expect(canvas).ToHaveCountAsync(0);
        await Page.WaitForFunctionAsync("gl => gl.isContextLost()", graphics);
        await Page.GoBackAsync();
        await Expect(Select("Motion")).ToBeEnabledAsync();
        await canvas.ScrollIntoViewIfNeededAsync();
        await Expect(canvas).ToBeVisibleAsync();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Expect(fallback).ToBeVisibleAsync();
        await Expect(profile).ToContainTextAsync("Paused");
        await Select("Render quality").PressAsync("End");
        await Expect(Select("Render quality")).ToHaveValueAsync("High");
        AssertNoUnexpectedBrowserErrors("effects fallback and disposal");
    }

    [Fact]
    public async Task ExportedSceneCanBeRestoredAndAnInvalidDraftLeavesThePreviewIntact()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        await Select("Preset").SelectOptionAsync("Halo");
        await Page.GetByRole(AriaRole.Slider, new() { Name = "Halo strength" }).PressAsync("PageDown");
        await Select("New layer").SelectOptionAsync("LuminousEdge");
        await Button("Add layer").ClickAsync();
        await Select("Render quality").SelectOptionAsync("High");
        await Select("Background").SelectOptionAsync("Waves");
        var source = Page.GetByRole(AriaRole.Region, new() { Name = "Source and export" });
        await Expect(source.Locator("pre[aria-label=Razor]")).ToContainTextAsync("BzsEffectKind.LuminousEdge");
        await Expect(source.Locator("pre[aria-label=Razor]")).ToContainTextAsync("BzsEffectQuality.High");
        var export = source.Locator("pre[aria-label=JSON]");
        await Expect(export).ToContainTextAsync("\"background\": \"Waves\"");
        var configuration = await export.InnerTextAsync();
        var draft = source.GetByRole(AriaRole.Textbox, new() { Name = "Scene JSON" });
        await draft.FillAsync(configuration.Replace("\"version\": 1", "\"version\": 99", StringComparison.Ordinal));
        await Button("Import JSON").ClickAsync();
        await Expect(source.GetByRole(AriaRole.Alert)).ToContainTextAsync("version 1");
        await Expect(draft).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(export).ToHaveTextAsync(configuration);
        await Expect(Select("Render quality")).ToHaveValueAsync("High");

        await Select("Background").SelectOptionAsync("Gradient");
        await Expect(export).ToContainTextAsync("\"background\": \"Gradient\"");
        await draft.FillAsync(configuration);
        await Button("Import JSON").ClickAsync();
        await Expect(source.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        await Expect(source.GetByText("Scene settings applied.")).ToBeVisibleAsync();
        await Expect(Select("Background")).ToHaveValueAsync("Waves");
        await Expect(export).ToHaveTextAsync(configuration);
        AssertNoUnexpectedBrowserErrors("effects configuration");
    }

    [Fact]
    public async Task MeasurementRestartsOnQualityChangeAndStopsWithThePreview()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        var profile = Page.GetByRole(AriaRole.Region, new() { Name = "Rendering measurements" });
        await Expect(profile).ToContainTextAsync("Aurora · Medium");
        await Expect(profile).ToContainTextAsync("frames/s");

        await Select("Render quality").SelectOptionAsync("High");
        await Expect(profile).ToContainTextAsync("Aurora · High");
        await Expect(profile).ToContainTextAsync("Collecting");
        await Expect(profile.GetByRole(AriaRole.Status)).ToContainTextAsync("frames/s");

        await Button("Stop preview").PressAsync("Enter");
        await Expect(profile.GetByRole(AriaRole.Status)).ToContainTextAsync("Idle");
        await Expect(profile.GetByRole(AriaRole.Status)).Not.ToContainTextAsync("frames/s");
        await Expect(Page.GetByText("Static background", new() { Exact = true })).ToBeVisibleAsync();
        await Button("Start preview").PressAsync("Enter");
        await Expect(profile.GetByRole(AriaRole.Status)).ToContainTextAsync("frames/s");
        await Select("Motion").SelectOptionAsync("Off");
        await Expect(profile.GetByRole(AriaRole.Status)).ToContainTextAsync("Paused");
        AssertNoUnexpectedBrowserErrors("shader sample");
    }

    [Fact]
    public async Task EditingOneLayerAndChangingAppearanceKeepsTheRestOfTheComposition()
    {
        BeginBrowserGateTest();
        await LoadAsync();

        await Select("Preset").SelectOptionAsync("Halo");
        var strength = Page.GetByRole(AriaRole.Slider, new() { Name = "Halo strength" });
        await strength.PressAsync("Home");
        await strength.PressAsync("ArrowRight");
        await Expect(strength).ToHaveValueAsync("0.05");
        var preview = Page.GetByRole(AriaRole.Region, new() { Name = "Live preview" });
        var halo = preview.Locator("[data-kind=Halo]:visible");
        await Expect(halo).ToHaveCSSAsync("opacity", "0.05");

        await Select("New layer").SelectOptionAsync("LuminousEdge");
        await Button("Add layer").PressAsync("Enter");
        var edge = preview.Locator("[data-kind=LuminousEdge]:visible");
        await Expect(edge).ToBeVisibleAsync();
        await Select("Background").SelectOptionAsync("Waves");
        await Select("Theme").SelectOptionAsync("Dark");
        await Select("Render quality").SelectOptionAsync("High");
        await Expect(preview.Locator("#effects-lab-canvas")).ToBeVisibleAsync();
        await Expect(preview.GetByRole(AriaRole.Heading, new() { Name = "Signal studio" })).ToHaveCSSAsync("color-scheme", "dark");
        await Expect(halo).ToHaveCSSAsync("opacity", "0.05");
        await Expect(edge).ToBeVisibleAsync();
        await Button("Remove Halo").PressAsync("Enter");
        await Expect(Select("New layer")).ToBeFocusedAsync();
        await Expect(halo).ToHaveCountAsync(0);
        await Expect(edge).ToBeVisibleAsync();
        await Expect(Select("Background")).ToHaveValueAsync("Waves");
        await Expect(Select("Theme")).ToHaveValueAsync("Dark");
        await Expect(Select("Render quality")).ToHaveValueAsync("High");
        AssertNoUnexpectedBrowserErrors("effects composition");
    }

    private ILocator Select(string name) => Page.GetByRole(AriaRole.Combobox, new() { Name = name, Exact = true });

    private ILocator Button(string name) => Page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private async Task LoadAsync()
    {
        var url = new Uri(new Uri(server.Urls.Root()), "labs/effects?culture=en-US");
        await Page.GotoAsync(url.AbsoluteUri);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Effects Lab", Exact = true })).ToBeVisibleAsync();
        await Expect(Select("Preset")).ToBeEnabledAsync();
    }
}
