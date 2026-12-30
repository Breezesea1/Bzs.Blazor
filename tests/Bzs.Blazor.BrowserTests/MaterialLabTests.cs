using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class MaterialLabTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task BackgroundChoiceMatchesThePreviewAfterResetAndImport()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        var choice = Page.GetByRole(AriaRole.Combobox, new() { Name = "Background", Exact = true });
        var profile = Page.GetByRole(AriaRole.Textbox, new() { Name = "Theme JSON" });
        var snippet = Page.GetByTestId("material-export-runtime");

        await Expect(choice).ToHaveValueAsync("True");
        await Expect(snippet).ToContainTextAsync("BzsOpticalBackground");
        await Expect(snippet).ToContainTextAsync("data:image/svg+xml;base64,");
        var panel = Page.GetByTestId("material-preview-panel");
        await MaterialSceneAssertions.WaitForSourceAsync(Page, panel, ribbon: true);
        await choice.SelectOptionAsync(new SelectOptionValue { Label = "Calibration stripes" });
        await MaterialSceneAssertions.WaitForSourceAsync(Page, panel, ribbon: false);
        await Expect(snippet).ToContainTextAsync("data:image/png;base64,");
        await choice.SelectOptionAsync(new SelectOptionValue { Label = "Plain" });
        await Expect(snippet).Not.ToContainTextAsync("BzsOpticalBackground");
        await Expect(choice).ToHaveValueAsync("False");
        var plain = await profile.InputValueAsync();

        await Page.GetByRole(AriaRole.Button, new() { Name = "Reset appearance" }).ClickAsync();
        await Expect(choice).ToHaveValueAsync("True");
        await Expect(snippet).ToContainTextAsync("BzsOpticalBackground");
        await Expect(snippet).ToContainTextAsync("data:image/svg+xml;base64,");
        await MaterialSceneAssertions.WaitForSourceAsync(Page, panel, ribbon: true);
        await profile.FillAsync(plain);
        await Page.GetByRole(AriaRole.Button, new() { Name = "Import JSON" }).ClickAsync();
        await Expect(choice).ToHaveValueAsync("False");
        await Expect(snippet).Not.ToContainTextAsync("BzsOpticalBackground");
        AssertNoUnexpectedBrowserErrors("Material background selection");
    }

    [Fact]
    public async Task LiveMaterialSettingsKeepTheDialogDraftAndAcceptedRecordSeparate()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        var editor = Page.GetByTestId("material-editor");
        var title = editor.GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        await title.FillAsync("Atlas");
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Colour scheme", Exact = true }).SelectOptionAsync("Dark");
        await Page.GetByRole(AriaRole.Combobox, new() { Name = "Panel material", Exact = true }).SelectOptionAsync("Solid");
        await Expect(editor).ToHaveCSSAsync("color-scheme", "dark");
        await Expect(Page.GetByTestId("material-preview-panel")).ToHaveCSSAsync("backdrop-filter", "none");
        await Expect(title).ToHaveValueAsync("Atlas");
        var submit = editor.GetByRole(AriaRole.Button, new() { Name = "Save draft" });
        await Expect(submit).ToHaveCSSAsync("background-color", "rgb(152, 206, 228)");
        await Page.GetByRole(AriaRole.Button, new() { Name = "Open edit dialog" }).ClickAsync();
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = "Edit project" });
        await Expect(dialog).ToBeVisibleAsync();
        await Expect(title).ToHaveValueAsync("Atlas");
        await title.FillAsync("");
        await submit.ClickAsync();
        await Expect(title).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(editor.GetByRole(AriaRole.Alert)).ToContainTextAsync("Enter a project name");
        await title.PressAsync("Alt+l");
        await Expect(Page.GetByTestId("material-source")).ToHaveTextAsync("Restore optical source");
        await Expect(title).ToBeFocusedAsync();
        await Expect(title).ToHaveAttributeAsync("aria-invalid", "true");
        await title.PressAsync("Alt+l");
        await Expect(Page.GetByTestId("material-source")).ToHaveTextAsync("Remove optical source");
        await title.FillAsync("Aurora");
        await submit.ClickAsync();
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(Page.GetByTestId("accepted-material-record")).ToContainTextAsync("Aurora");
        await title.FillAsync("Temporary");
        await editor.GetByRole(AriaRole.Button, new() { Name = "Cancel edits" }).ClickAsync();
        await Expect(title).ToHaveValueAsync("Aurora");
        await Expect(Page.GetByTestId("accepted-material-record")).ToContainTextAsync("Saved · 1");
    }

    [Fact]
    public async Task SourceAndContextRecoveryPreserveInvalidWorkAndSelection()
    {
        BeginBrowserGateTest();
        await Page.AddInitScriptAsync("""
            const getContext = HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext = function(type, ...args) {
                const value = getContext.call(this, type, ...args);
                if (type === 'webgl' && value) window.labRenderer = value;
                return value;
            };
            """);
        await LoadAsync();
        var panel = Page.GetByTestId("material-preview-panel");
        var editor = Page.GetByTestId("material-editor");
        var workspace = editor.GetByRole(AriaRole.Combobox, new() { Name = "Workspace" });
        var title = editor.GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        await Expect(panel).ToHaveAttributeAsync("data-bzs-optical-active", "");
        await workspace.PressAsync("ArrowDown");
        await Expect(workspace).ToHaveAttributeAsync("aria-expanded", "true");
        await workspace.PressAsync("ArrowDown");
        await workspace.PressAsync("Enter");
        await Expect(workspace).ToContainTextAsync("Library");
        await title.FillAsync("   ");
        await Expect(title).ToHaveAttributeAsync("aria-invalid", "true");
        await title.EvaluateAsync("field => field.setSelectionRange(1, 3)");
        await title.PressAsync("Alt+l");
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
        await CheckDraftAsync();
        await title.PressAsync("Alt+l");
        await Expect(panel).ToHaveAttributeAsync("data-bzs-optical-active", "");
        await CheckDraftAsync();

        var supported = await Page.EvaluateAsync<bool>("""
            () => {
                window.labLoss = window.labRenderer.getExtension("WEBGL_lose_context");
                window.labLoss?.loseContext();
                return !!window.labLoss;
            }
            """);
        if (supported)
        {
            await Expect(panel).ToHaveCSSAsync("backdrop-filter", "blur(18px) saturate(1.35)");
            await CheckDraftAsync();
            await Page.EvaluateAsync("() => window.labLoss.restoreContext()");
            await Expect(panel).ToHaveAttributeAsync("data-bzs-optical-active", "");
            await CheckDraftAsync();
        }

        await title.FillAsync("Retained");
        await title.PressAsync("Enter");
        await Expect(Page.GetByTestId("accepted-material-record")).ToContainTextAsync("Retained · Library · Saved · 1");
        AssertNoUnexpectedBrowserErrors("material recovery");

        async Task CheckDraftAsync()
        {
            await Expect(title).ToBeFocusedAsync();
            await Expect(title).ToHaveValueAsync("   ");
            await Expect(title).ToHaveAttributeAsync("aria-invalid", "true");
            await Expect(workspace).ToContainTextAsync("Library");
            await Expect(panel).ToHaveCSSAsync("color-scheme", "light");
            Assert.Equal(new[] { 1, 3 }, await title.EvaluateAsync<int[]>("field => [field.selectionStart, field.selectionEnd]"));
        }
    }

    [Fact]
    public async Task EditingExportsChangesOnlyAnAcceptedPreviewAndKeepsTheDraft()
    {
        BeginBrowserGateTest();
        await LoadAsync();
        var title = Page.GetByTestId("material-editor").GetByRole(AriaRole.Textbox, new() { Name = "Project name" });
        await title.FillAsync("Draft in progress");
        var json = Page.GetByRole(AriaRole.Textbox, new() { Name = "Theme JSON" });
        var apply = Page.GetByRole(AriaRole.Button, new() { Name = "Import JSON" });
        var original = await json.InputValueAsync();
        var accepted = original.Replace("#1B5C79", "#21528E").Replace("\"spacing\": 4", "\"spacing\": 6");
        await json.FillAsync(accepted);
        await apply.ClickAsync();
        var save = Page.GetByTestId("material-editor").GetByRole(AriaRole.Button, new() { Name = "Save draft" });
        await Expect(save).ToHaveCSSAsync("background-color", "rgb(33, 82, 142)");
        await Expect(Page.GetByTestId("material-export-css")).ToContainTextAsync("--bzs-primary:#21528E");
        await Expect(Page.GetByTestId("material-export-csharp")).ToContainTextAsync("#21528E");
        await json.FillAsync("{\"version\":99}");
        await apply.ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Alert)).ToContainTextAsync("version 1");
        await Expect(save).ToHaveCSSAsync("background-color", "rgb(33, 82, 142)");
        await Expect(title).ToHaveValueAsync("Draft in progress");
        await json.FillAsync(original);
        await apply.ClickAsync();
        await Expect(save).ToHaveCSSAsync("background-color", "rgb(27, 92, 121)");
        await Expect(Page.GetByRole(AriaRole.Alert)).ToHaveCountAsync(0);
        AssertNoUnexpectedBrowserErrors("material theme export");
    }

    private async Task LoadAsync()
    {
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.MaterialLab, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("material-settings").GetByRole(AriaRole.Combobox).First).ToBeEnabledAsync();
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StandaloneMaterialLabTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(null, "材质实验室", "项目名称", "保存草稿")]
    [InlineData(DemoDestinationUrls.English, "Material Lab", "Project name", "Save draft")]
    public async Task IndependentHostLoadsPolicyAndAcceptsAnEdit(
        string? culture, string heading, string label, string save)
    {
        BeginBrowserGateTest(culture ?? "zh-Hans");
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.MaterialLab, culture));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = heading, Exact = true })).ToBeVisibleAsync();
        var form = Page.GetByTestId("material-editor");
        var field = form.GetByRole(AriaRole.Textbox, new() { Name = label });
        await Expect(field).ToBeEnabledAsync();
        var background = Page.GetByRole(AriaRole.Combobox, new() { Name = culture is null ? "背景" : "Background", Exact = true });
        await Expect(background).ToHaveValueAsync("True");
        var size = Page.GetByRole(AriaRole.Slider, new() { Name = culture is null ? "字号" : "Body size", Exact = true });
        await size.PressAsync("ArrowRight");
        await Expect(form.GetByRole(AriaRole.Button, new() { Name = save })).ToHaveCSSAsync("font-size", "15px");
        var nonce = await Page.Locator("meta[name=bzs-lab-style]").EvaluateAsync<string>("e => e.nonce");
        Assert.False(string.IsNullOrWhiteSpace(nonce));
        var policy = await Page.Locator("meta[http-equiv='Content-Security-Policy' i]").GetAttributeAsync("content");
        Assert.Equal($"style-src 'self' 'nonce-{nonce}'", policy);
        Assert.Equal(nonce, await Page.GetByTestId("material-theme").Locator("style[nonce]").EvaluateAsync<string>("e => e.nonce"));
        await field.FillAsync("银河 Atlas");
        await form.GetByRole(AriaRole.Button, new() { Name = save }).ClickAsync();
        await Expect(Page.GetByTestId("accepted-material-record")).ToContainTextAsync("银河 Atlas");
        AssertNoUnexpectedBrowserErrors("standalone material lab");
    }
}
