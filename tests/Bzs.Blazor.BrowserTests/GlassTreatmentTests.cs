using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GlassTreatmentTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task AStandaloneFieldSoftensItsSurroundingsAndProtectsTheTextWhileEditing()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        var email = Page.GetByLabel("Work email");
        await Expect(email).ToBeEnabledAsync();
        await email.FillAsync("draft@example.org");
        await email.PressAsync("Tab");
        await Expect(email).Not.ToBeFocusedAsync();
        var resting = await email.EvaluateAsync<string>("el => getComputedStyle(el).backdropFilter");
        output.WriteLine($"Input detail at rest {resting}");
        Assert.Contains("blur(", resting);
        await email.FocusAsync();
        await Expect(email).ToBeFocusedAsync();
        await Expect(email).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(email).ToHaveValueAsync("draft@example.org");
        await email.PressAsync("Tab");
        await Expect(email).ToHaveCSSAsync("backdrop-filter", resting);
        await Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        await Expect(email).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(email).ToHaveValueAsync("draft@example.org");
    }

    [Fact]
    public async Task AStandaloneFieldBlursVisibleDetailBeforeAnEdit()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        var email = Page.GetByLabel("Work email");
        await email.ScrollIntoViewIfNeededAsync();
        await email.EvaluateAsync("""
            el => {
                el.parentElement.style.background = 'repeating-linear-gradient(90deg, black 0 8px, white 8px 16px)';
                el.style.setProperty('--bzs-glass-blur', '0px');
            }
            """);
        var sharp = await DetailAsync();
        await email.EvaluateAsync("el => el.style.removeProperty('--bzs-glass-blur')");
        var blurred = await DetailAsync();
        await email.FocusAsync();
        var editing = await DetailAsync();
        output.WriteLine($"Field detail without blur {sharp}, at rest {blurred}, focused {editing}.");
        Assert.True(sharp >= 25 && blurred < sharp * .4 && editing < 5);

        async Task<int> DetailAsync()
        {
            var png = PngScreenshot.Load(await email.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
            var row = Enumerable.Range(png.Width / 2, png.Width / 3).Select(x => png[x, png.Height / 2].R).ToArray();
            return row.Max() - row.Min();
        }
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task TheSelectorCatchesATravellingReflectionWithoutOpening(bool optical, bool dark)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        var destination = optical ? ReferenceDirectory.Find("select")!.Destination : DemoCatalogDestinations.Forms;
        await Page.GotoAsync(server.Urls.To(destination, DemoDestinationUrls.English));
        var selector = Page.GetByRole(AriaRole.Combobox, new() { Name = optical ? "Office" : "Workspace" });
        if (optical)
        {
            await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "Solid background" })).ToBeEnabledAsync();
            await Expect(selector).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 8_000 });
        }
        else
        {
            await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        }
        if (dark)
        {
            var change = optical
                ? Page.GetByRole(AriaRole.Button, new() { Name = "Dark preview", Exact = true })
                : Page.GetByRole(AriaRole.Group, new() { Name = "Theme mode" })
                    .GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true });
            await change.ClickAsync();
            await Expect(change).ToHaveAttributeAsync("aria-pressed", "true");
        }
        await selector.EvaluateAsync("el => el.scrollIntoView({ block: 'center', behavior: 'instant' })");
        await Page.Mouse.MoveAsync(0, 0);
        var box = (await selector.BoundingBoxAsync())!;
        var x = (int)(box.Width * .56);
        var rest = await ReadReflectionAsync();
        await Page.Mouse.MoveAsync(box.X + x, box.Y + 1);
        var lit = await ReadReflectionAsync();
        await Page.Mouse.MoveAsync(box.X + x - 100, box.Y + 1);
        var away = await ReadReflectionAsync();
        output.WriteLine($"Reflected light on selector (optical {optical}, dark {dark}) {rest:F1}, {lit:F1}, {away:F1}.");
        // The reflection is cool on white and bright on dark surfaces.
        Assert.True(dark ? lit > Math.Max(rest, away) + 4 : lit < Math.Min(rest, away) - 4,
            "The control must reflect the local light, including over a refracted image.");
        Assert.InRange(Math.Abs(rest - away), 0, 2);
        await Expect(selector).ToHaveAttributeAsync("aria-expanded", "false");

        async Task<double> ReadReflectionAsync()
        {
            await Page.EvaluateAsync("() => new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)))");
            var png = PngScreenshot.Load(await selector.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
            return Enumerable.Range(x - 6, 13).Average(column =>
                Enumerable.Range(0, 4).Average(row => (double)png[column, row].R));
        }
    }

    [Fact]
    public async Task AFreeStandingSecondaryButtonDiffusesTheBackingWithoutASecondPassInsideAPanel()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("landing-page")).ToHaveAttributeAsync("data-interactive", "true");
        var demo = Page.GetByTestId("landing-demo-strip");
        var action = demo.GetByRole(AriaRole.Button, new() { Name = "Secondary", Exact = true });
        await Expect(action).ToBeEnabledAsync();
        var filter = await action.EvaluateAsync<string>("el => getComputedStyle(el).backdropFilter");
        Assert.Contains("blur(", filter);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.MaterialLab, DemoDestinationUrls.English));
        var panel = Page.GetByTestId("material-preview-panel");
        var cancel = panel.GetByRole(AriaRole.Button, new() { Name = "Cancel edits", Exact = true });
        var name = panel.GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        await Expect(name).ToBeEnabledAsync();
        var saved = await name.InputValueAsync();
        await name.FillAsync("Unsaved changes");
        await Expect(cancel).ToBeEnabledAsync();
        await Expect(cancel).ToHaveCSSAsync("backdrop-filter", "none");
        await cancel.PressAsync("Enter");
        await Expect(name).ToHaveValueAsync(saved);
        await Expect(cancel).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(1440)]
    [InlineData(768)]
    [InlineData(390)]
    public async Task LandingLensMovesInBothDirectionsAndKeepsItsPositionAcrossMaterialChanges(int width)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(width, 960);
        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));
        var hero = Page.GetByTestId("landing-hero");
        var slider = hero.GetByRole(AriaRole.Slider, new() { Name = "Lens position" });
        var lens = hero.GetByTestId("landing-lens");
        var material = hero.GetByRole(AriaRole.Switch, new() { Name = "Glass surface" });
        await Expect(slider).ToBeEnabledAsync(new() { Timeout = 8000 });
        await Expect(lens).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 8000 });
        await slider.PressAsync("Home");
        await Expect(slider).ToHaveValueAsync("0");
        var start = (await lens.BoundingBoxAsync())!;
        await slider.PressAsync("ArrowRight");
        Assert.True((await lens.BoundingBoxAsync())!.X > start.X);
        await slider.PressAsync("End");
        var end = (await lens.BoundingBoxAsync())!;
        Assert.True(end.X > start.X + 100);
        await slider.PressAsync("ArrowLeft");
        var selected = (await lens.BoundingBoxAsync())!;
        Assert.True(selected.X < end.X);
        await Expect(slider).ToBeFocusedAsync();

        await material.PressAsync("Space");
        await Expect(material).Not.ToBeCheckedAsync();
        await Expect(material).ToBeFocusedAsync();
        await material.PressAsync("Space");
        await Expect(material).ToBeCheckedAsync();
        Assert.InRange((await lens.BoundingBoxAsync())!.X, selected.X - 1, selected.X + 1);
        await Page.Mouse.MoveAsync(selected.X + selected.Width / 2, selected.Y + selected.Height / 2);
        await Page.Mouse.DownAsync();
        await Page.Mouse.MoveAsync(start.X + start.Width / 2, start.Y + start.Height / 2, new() { Steps = 8 });
        await Page.Mouse.UpAsync();
        Assert.InRange((await lens.BoundingBoxAsync())!.X, start.X - 3, start.X + 3);
        AssertNoUnexpectedBrowserErrors("Interactive landing lens");
    }

    [Theory]
    [InlineData("Workspace")]
    [InlineData("Review areas")]
    public async Task ChangingThePageBehindAnOpenSearchDoesNotShowThroughTheEdit(string label)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync();
        var trigger = Page.GetByRole(AriaRole.Combobox, new() { Name = label });
        await trigger.ClickAsync();
        var search = Page.GetByRole(AriaRole.Searchbox, new() { Name = "Search options" });
        await search.FillAsync("re");
        await search.EvaluateAsync("el => el.setSelectionRange(0, 1)");
        await Page.EvaluateAsync("""
            () => {
                const backing = document.createElement('div');
                backing.id = 'moving-backing';
                Object.assign(backing.style, {position:'fixed', inset:'0', zIndex:'50', pointerEvents:'none'});
                document.body.append(backing);
            }
            """);
        var dark = await SampleAsync("black");
        var light = await SampleAsync("white");
        output.WriteLine($"Search {label} over dark {dark} and light {light}.");
        Assert.InRange(Math.Abs(light - dark), 0, 1);
        await Expect(search).ToBeFocusedAsync();
        await Expect(search).ToHaveValueAsync("re");
        Assert.True(await search.EvaluateAsync<bool>("el => el.selectionStart === 0 && el.selectionEnd === 1"));
        await search.PressAsync("Escape");
        await Expect(trigger).ToBeFocusedAsync();

        async Task<int> SampleAsync(string colour)
        {
            await Page.EvaluateAsync("colour => document.getElementById('moving-backing').style.background = colour", colour);
            var png = PngScreenshot.Load(await search.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
            return png[png.Width / 2, png.Height / 2].R;
        }
    }

    [Fact]
    public async Task OpticalPreviewFollowsTheSelectedOfficeThroughSolidAndBack()
    {
        BeginBrowserGateTest();
        var entry = ReferenceDirectory.Find("select")!;
        await Page.GotoAsync(server.Urls.To(entry.Destination, DemoDestinationUrls.English));
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
        var office = preview.GetByRole(AriaRole.Combobox, new() { Name = "Office" });
        var settings = Page.GetByRole(AriaRole.Group, new() { Name = "Example settings" });
        var solid = settings.GetByRole(AriaRole.Button, new() { Name = "Solid background" });
        await Expect(solid).ToBeEnabledAsync();
        await Expect(office).ToHaveAttributeAsync("aria-expanded", "false");
        await Expect(office).ToHaveCSSAsync("backdrop-filter", "none", new() { Timeout = 5000 });
        await office.PressAsync("Enter");
        var choices = Page.GetByRole(AriaRole.Listbox, new() { Name = "Office" });
        await Expect(choices).ToBeVisibleAsync();
        await Expect(choices).ToHaveCSSAsync("backdrop-filter", "none");
        await choices.GetByRole(AriaRole.Option, new() { Name = "Harbor" }).ClickAsync();
        await Expect(office).ToBeFocusedAsync();
        await Expect(office).ToContainTextAsync("Harbor");
        await solid.PressAsync("Space");
        await Expect(solid).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(office).ToContainTextAsync("Harbor");
        await solid.PressAsync("Space");
        await Expect(solid).ToHaveAttributeAsync("aria-pressed", "false");
        await Expect(office).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(office).ToContainTextAsync("Harbor");
        AssertNoUnexpectedBrowserErrors("Optical select preview");
    }
}
