using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class OpticalFieldTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Theory]
    [InlineData("text-input", "Project name", "Orion")]
    [InlineData("password-input", "Example password", "Draft")]
    [InlineData("text-area", "Release notes", "Draft")]
    [InlineData("number-input", "Seats", "25")]
    public async Task AnIndependentFieldSoftensTheOpticalSourceAndProtectsTheEdit(
        string component, string label, string draft)
    {
        var (field, solid) = await OpenFieldAsync(component, label);
        var sharp = await DetailAsync(field);
        await field.EvaluateAsync("el => el.style.removeProperty('--bzs-glass-blur')");
        var soft = await DetailAsync(field);
        await field.FillAsync(draft);
        await Expect(field).ToBeFocusedAsync();
        var editing = await DetailAsync(field);
        output.WriteLine($"Optical field {component} detail at 0px {sharp}, at rest {soft}, focused {editing}.");
        Assert.True(sharp >= 25 && soft < sharp * .4 && editing < 5);
        await field.PressAsync("Tab");
        await Expect(field).Not.ToBeFocusedAsync();
        var restored = await DetailAsync(field);
        Assert.True(restored >= 5 && restored < sharp * .4);
        await solid.PressAsync("Space");
        await Expect(solid).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(field).ToHaveValueAsync(draft);
        await solid.PressAsync("Space");
        await Expect(solid).ToHaveAttributeAsync("aria-pressed", "false");
        await field.EvaluateAsync("el => el.style.setProperty('--bzs-glass-blur', '0px')");
        await Expect(field).ToHaveValueAsync(draft);
        Assert.True(await DetailAsync(field) >= 25);
        AssertNoUnexpectedBrowserErrors("Optical field edit");
    }

    [Fact]
    public async Task TheAutocompleteActionClearsTheSelectionOverARefractedField()
    {
        var field = await CheckPickerAsync("autocomplete", "City");
        await field.FillAsync("Har");
        await Page.GetByRole(AriaRole.Option, new() { Name = "Harbor", Exact = true }).ClickAsync();
        await Expect(field).ToHaveValueAsync("Harbor");
        await field.PressAsync("Tab");
        await Expect(field).Not.ToBeFocusedAsync();
        Assert.InRange(await DetailAsync(field), 5, 24);
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
        await preview.GetByRole(AriaRole.Button, new() { Name = "Clear", Exact = true }).ClickAsync();
        await Expect(field).ToHaveValueAsync("");
        await Expect(preview.GetByText("City · None selected", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Optical autocomplete and clear");
    }

    [Fact]
    public async Task TheCalendarActionOpensOverARefractedFieldAndReturnsFocusToTheDate()
    {
        var field = await CheckPickerAsync("date-input", "Dispatch date");
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
        await preview.GetByRole(AriaRole.Button, new() { Name = "Open calendar", Exact = true }).ClickAsync();
        var calendar = preview.GetByRole(AriaRole.Dialog, new() { Name = "Choose a date" });
        var day = calendar.GetByRole(AriaRole.Gridcell, new() { Name = "Wednesday, June 10, 2026" });
        await Expect(day).ToBeVisibleAsync();
        await day.ClickAsync();
        await Expect(calendar).Not.ToBeVisibleAsync();
        await Expect(field).ToBeFocusedAsync();
        await Expect(field).ToHaveValueAsync("2026-06-10");
        await field.PressAsync("ArrowDown");
        await Expect(day).ToBeFocusedAsync();
        await day.PressAsync("ArrowRight");
        var next = calendar.GetByRole(AriaRole.Gridcell, new() { Name = "Thursday, June 11, 2026" });
        await Expect(next).ToBeFocusedAsync();
        await next.PressAsync("Enter");
        await Expect(field).ToBeFocusedAsync();
        await Expect(field).ToHaveValueAsync("2026-06-11");
        Assert.InRange(await DetailAsync(field), 0, 4);
        await field.PressAsync("Tab");
        await Expect(field).Not.ToBeFocusedAsync();
        Assert.InRange(await DetailAsync(field), 5, 24);
        AssertNoUnexpectedBrowserErrors("Optical calendar and edit");
    }

    [Fact]
    public async Task AnOpticalTagEditorFollowsTheEntryWhenTagsAreAddedAndRemoved()
    {
        var field = await CheckPickerAsync("tag-input", "Topics");
        await field.FillAsync("Planning");
        await field.PressAsync("Enter");
        var remove = Page.GetByRole(AriaRole.Button, new() { Name = "Remove Planning", Exact = true });
        await Expect(remove).ToBeVisibleAsync();
        await field.PressAsync("Tab");
        await Expect(field).Not.ToBeFocusedAsync();
        Assert.InRange(await DetailAsync(field), 5, 24);
        await remove.ClickAsync();
        await Expect(remove).Not.ToBeVisibleAsync();
        await field.FocusAsync();
        Assert.InRange(await DetailAsync(field), 0, 4);
        await field.PressAsync("Tab");
        Assert.InRange(await DetailAsync(field), 5, 24);
        AssertNoUnexpectedBrowserErrors("Optical tag entry");
    }

    [Fact]
    public async Task AnOpticalCascaderKeepsEachNativeChoiceLegibleWhileTheNextOneLoads()
    {
        var region = await CheckPickerAsync("cascader", "Region", aboveText: true);
        var depot = Page.GetByRole(AriaRole.Combobox, new() { Name = "Depot", Exact = true });
        await Expect(depot).ToBeDisabledAsync();
        await region.SelectOptionAsync(new SelectOptionValue { Label = "Coast" });
        await Expect(depot).ToBeEnabledAsync();
        await depot.SelectOptionAsync(new SelectOptionValue { Label = "Harbor depot" });
        await Expect(Page.GetByText("Route · Coast / Harbor depot", new() { Exact = true })).ToBeVisibleAsync();
        await depot.FocusAsync();
        await depot.PressAsync("Tab");
        await Expect(depot).Not.ToBeFocusedAsync();
        await DisableNativeFilterAsync(depot);
        var sharp = await DetailAsync(depot, aboveText: true);
        await depot.EvaluateAsync("el => el.style.removeProperty('--bzs-glass-blur')");
        var soft = await DetailAsync(depot, aboveText: true);
        Assert.True(sharp >= 25 && soft < sharp * .4, $"Depot detail {sharp} to {soft}.");
        AssertNoUnexpectedBrowserErrors("Optical branch choices");
    }

    [Fact]
    public async Task AnElevatedCardSoftensTheSourceAndKeepsItsActionWhenGlassIsDisabled()
    {
        var (preview, solid) = await OpenStripedExampleAsync("card");
        var card = preview.GetByRole(AriaRole.Article, new() { Name = "Design review" });
        await Expect(card).ToBeVisibleAsync();
        await DisableNativeFilterAsync(card);
        var sharp = await DetailAsync(card);
        await card.EvaluateAsync("el => el.style.removeProperty('--bzs-glass-blur')");
        var soft = await DetailAsync(card);
        output.WriteLine($"Card detail at 0px {sharp}, at rest {soft}.");
        Assert.True(sharp >= 25 && soft < sharp * .4);
        var options = Page.GetByRole(AriaRole.Group, new() { Name = "Example settings" });
        await options.GetByRole(AriaRole.Button).First.ClickAsync();
        await card.GetByRole(AriaRole.Button, new() { Name = "Join" }).ClickAsync();
        var leave = card.GetByRole(AriaRole.Button, new() { Name = "Leave" });
        await Expect(leave).ToBeEnabledAsync();
        await solid.ClickAsync();
        await Expect(solid).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(leave).ToBeEnabledAsync();
        Assert.InRange(await DetailAsync(card), 0, 4);
        await leave.PressAsync("Enter");
        await Expect(card.GetByRole(AriaRole.Button, new() { Name = "Join" })).ToBeEnabledAsync();
        AssertNoUnexpectedBrowserErrors("Optical card and action");
    }

    private async Task<ILocator> CheckPickerAsync(string component, string label, bool aboveText = false)
    {
        var (field, _) = await OpenFieldAsync(component, label);
        var sharp = await DetailAsync(field, aboveText);
        await field.EvaluateAsync("el => el.style.removeProperty('--bzs-glass-blur')");
        var soft = await DetailAsync(field, aboveText);
        await field.FocusAsync();
        var editing = await DetailAsync(field, aboveText);
        output.WriteLine($"Optical field {component} detail at 0px {sharp}, at rest {soft}, focused {editing}.");
        Assert.True(sharp >= 25 && soft < sharp * .4 && editing < 5);
        await field.PressAsync("Tab");
        await Expect(field).Not.ToBeFocusedAsync();
        Assert.InRange(await DetailAsync(field, aboveText), 5, 24);
        return field;
    }

    [Fact]
    public async Task RefractionShiftsTheRimOfAFieldButNotItsTextArea()
    {
        var (field, _) = await OpenFieldAsync(diagonal: true);
        await field.EvaluateAsync("el => el.style.setProperty('--bzs-glass-refraction', '0px')");
        var zero = await CaptureAsync(field);
        await field.EvaluateAsync("el => el.style.setProperty('--bzs-glass-refraction', '10px')");
        var ten = await CaptureAsync(field);
        int Shift(int y) => Enumerable.Range(-7, 15).MinBy(shift => Enumerable.Range(42, zero.Width - 84)
            .Sum(x => Math.Pow(ten[x, y].G - zero[x + shift, y].G, 2)));
        var edge = Shift(2);
        var middle = Shift(zero.Height / 2);
        output.WriteLine($"Field refraction, 0 to 10px. Edge {edge}px, middle {middle}px.");
        Assert.InRange(Math.Abs(edge), 2, 7);
        Assert.InRange(Math.Abs(middle), 0, 1);
    }

    [Fact]
    public async Task ReadOnlyAndDisabledFieldsKeepASolidFillUntilEditingIsAvailable()
    {
        var (field, _) = await OpenFieldAsync();
        await field.FillAsync("Orion");
        await field.PressAsync("Tab");
        Assert.True(await DetailAsync(field) >= 25);
        foreach (var property in new[] { "readOnly", "disabled" })
        {
            await field.EvaluateAsync("(el, key) => el[key] = true", property);
            await Expect(field).Not.ToBeEditableAsync();
            Assert.InRange(await DetailAsync(field), 0, 4);
            await field.EvaluateAsync("(el, key) => el[key] = false", property);
            await Expect(field).ToBeEditableAsync();
            Assert.True(await DetailAsync(field) >= 25);
            await Expect(field).ToHaveValueAsync("Orion");
        }
        AssertNoUnexpectedBrowserErrors("Read-only and disabled optical fields");
    }

    [Fact]
    public async Task MovingAndHidingAFieldLeavesOnlyTheOriginalSceneBehind()
    {
        var (field, _) = await OpenFieldAsync();
        await field.EvaluateAsync("""
            el => {
                el.style.width = '58%';
                el.style.setProperty('--bzs-glass-blur', '18px');
            }
            """);
        Assert.InRange(await DetailAsync(field), 5, 24);
        var start = (await field.BoundingBoxAsync())!;
        async Task<int> VacatedDetailAsync()
        {
            await SettleAsync();
            var png = PngScreenshot.Load(await Page.ScreenshotAsync(new()
            {
                Scale = ScreenshotScale.Css,
                Clip = new() { X = start.X + 32, Y = start.Y + 12, Width = 80, Height = 10 }
            }));
            return Detail(png);
        }

        foreach (var property in new[] { "visibility", "opacity" })
        {
            await field.EvaluateAsync("(el, key) => el.style[key] = key === 'opacity' ? '0' : 'hidden'", property);
            Assert.True(await VacatedDetailAsync() > 210, $"Hiding the field using {property} left a visible reflection.");
            await field.EvaluateAsync("(el, key) => el.style[key] = ''", property);
            Assert.InRange(await DetailAsync(field), 5, 24);
        }
        foreach (var property in new[] { "transform", "translate" })
        {
            await field.EvaluateAsync("""
                (el, key) => {
                    el.style.transformOrigin = '25% 50%';
                    el.style[key] = key === 'transform' ? 'translateX(142px) scale(.9)' : '142px';
                }
                """, property);
            Assert.InRange(await DetailAsync(field), 5, 24);
            Assert.True(await VacatedDetailAsync() > 210, $"Moving the field using {property} left an optical trail.");
            await field.EvaluateAsync("(el, key) => el.style[key] = ''", property);
        }
        await field.EvaluateAsync("el => el.remove()");
        Assert.True(await VacatedDetailAsync() > 210);
        AssertNoUnexpectedBrowserErrors("Moving, hiding and removing a field");
    }

    [Fact]
    public async Task EditingKeepsTheAuthorsPositionAndSelectionAcrossMaterialChanges()
    {
        var (field, solid) = await OpenFieldAsync();
        // A consumer positions the field's container using an ordinary class.
        await field.EvaluateAsync("""
            el => {
                const sheet = new CSSStyleSheet();
                sheet.replaceSync('.positioned-editor { position: absolute; right: 10px; top: 4px; width: 220px; }');
                document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
                const frame = el.parentElement;
                frame.parentElement.style.position = 'relative';
                frame.parentElement.style.minHeight = '84px';
                frame.classList.add('positioned-editor');
            }
            """);
        await SettleAsync();
        var start = (await field.BoundingBoxAsync())!;
        // Keep glyphs left of the pixel sample even with wider system fonts.
        const string draft = "Review";
        await field.FillAsync(draft);
        await field.EvaluateAsync("el => { el.setSelectionRange(1, 5); window.editor = el; }");
        await CheckPositionAsync();
        foreach (var state in new[] { "true", "false" })
        {
            // Programmatic activation avoids transferring keyboard focus.
            await solid.EvaluateAsync("button => button.click()");
            await Expect(solid).ToHaveAttributeAsync("aria-pressed", state);
            await Expect(field).ToBeFocusedAsync();
            await Expect(field).ToHaveValueAsync(draft);
            Assert.True(await field.EvaluateAsync<bool>(
                "el => el === window.editor && el.selectionStart === 1 && el.selectionEnd === 5"));
            await CheckPositionAsync();
            Assert.InRange(await DetailAsync(field), 0, 4);
        }
        await field.PressAsync("Tab");
        await CheckPositionAsync();
        Assert.True(await DetailAsync(field) >= 25);
        AssertNoUnexpectedBrowserErrors("Positioned optical edit");

        async Task CheckPositionAsync()
        {
            await SettleAsync();
            var current = (await field.BoundingBoxAsync())!;
            Assert.InRange(Math.Abs(start.X - current.X), 0, 1);
            Assert.InRange(Math.Abs(start.Y - current.Y), 0, 1);
        }
    }

    private Task SettleAsync() =>
        Page.EvaluateAsync("() => new Promise(done => requestAnimationFrame(() => requestAnimationFrame(done)))");

    private async Task<PngScreenshot> CaptureAsync(ILocator field)
    {
        await SettleAsync();
        return PngScreenshot.Load(await field.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
    }

    private async Task<int> DetailAsync(ILocator field, bool aboveText = false) =>
        Detail(await CaptureAsync(field), aboveText);

    private static int Detail(PngScreenshot png, bool aboveText = false)
    {
        // The two narrow native selects have text across the middle of the
        // signal. Measure in their top padding, away from glyphs and the rim.
        var y = aboveText ? png.Height / 4 : png.Height / 2;
        var row = Enumerable.Range(png.Width / 2, png.Width / 3).Select(x => png[x, y].R).ToArray();
        return row.Max() - row.Min();
    }

    private async Task<(ILocator Field, ILocator Solid)> OpenFieldAsync(
        string component = "text-input", string label = "Project name", bool diagonal = false)
    {
        var (preview, solid) = await OpenStripedExampleAsync(component, diagonal);
        var field = preview.GetByLabel(label, new() { Exact = true });
        await Expect(field).ToBeEnabledAsync();
        await field.ScrollIntoViewIfNeededAsync();
        await DisableNativeFilterAsync(field);
        return (field, solid);
    }

    private async Task<(ILocator Preview, ILocator Solid)> OpenStripedExampleAsync(
        string component, bool diagonal = false)
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        // Use a known input signal instead of relying on how much detail the
        // artwork happens to contain where the example is laid out.
        await Page.AddInitScriptAsync($$"""
            const property = Object.getOwnPropertyDescriptor(HTMLImageElement.prototype, "src");
            Object.defineProperty(HTMLImageElement.prototype, "src", {
                ...property,
                set(url) {
                    if (this.crossOrigin === "anonymous" && url.startsWith("data:image/svg+xml")) {
                        const canvas = document.createElement("canvas");
                        canvas.width = 960;
                        canvas.height = 200;
                        const g = canvas.getContext("2d");
                        g.fillStyle = "white";
                        g.fillRect(0, 0, canvas.width, canvas.height);
                        g.fillStyle = "black";
                        if ({{(diagonal ? "true" : "false")}}) g.transform(1, 0, .7, 1, 0, 0);
                        for (let i = -160; i < canvas.width; i += 16) g.fillRect(i, 0, 8, canvas.height);
                        url = canvas.toDataURL();
                        this.addEventListener("load", () => window.stripesReady = true, {once:true});
                    }
                    property.set.call(this, url);
                }
            });
            """);
        var entry = ReferenceDirectory.Find(component)!;
        await Page.GotoAsync(server.Urls.To(entry.Destination, DemoDestinationUrls.English));
        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "Component preview" });
        var solid = Page.GetByRole(AriaRole.Button, new() { Name = "Solid background", Exact = true });
        await Expect(solid).ToBeEnabledAsync();
        await Page.WaitForFunctionAsync("() => window.stripesReady === true");
        return (preview, solid);
    }

    private static Task DisableNativeFilterAsync(ILocator field) =>
        // Remove the native CSS filter as a possible explanation for softened
        // detail. The optical background should supply the filtered pixels.
        field.EvaluateAsync("""
            el => {
                el.style.setProperty('backdrop-filter', 'none', 'important');
                el.style.setProperty('-webkit-backdrop-filter', 'none', 'important');
                el.style.setProperty('--bzs-glass-blur', '0px');
            }
            """);
}
