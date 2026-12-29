using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class ReferenceEffectsPublishedTests(StandaloneWebAssemblyFixture server) : ReferenceEffectsJourneys
{
    [Fact]
    public Task GalleryFallbackWorksUnderThePublishedBasePath() => GalleryFallbackAsync(server.Urls);

    [Fact]
    public async Task ChineseIndexLinksToTheEditableEffectTextReference()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Components, DemoDestinationUrls.Chinese));
        var index = Page.GetByRole(AriaRole.Main);
        await index.GetByRole(AriaRole.Textbox, new() { Name = "搜索组件" }).FillAsync("BzsEffectText");
        var link = index.GetByRole(AriaRole.Link, new() { Name = "文字动效 BzsEffectText", Exact = true });
        var url = new Uri(server.Urls.Root(DemoDestinationUrls.Chinese));
        await link.PressAsync("Enter");
        await Expect(Page).ToHaveURLAsync(new Uri(url, "components/effect-text?culture=zh-Hans").AbsoluteUri);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync("文字动效");

        var settings = Page.GetByRole(AriaRole.Group, new() { Name = "示例设置" });
        var typing = settings.GetByRole(AriaRole.Button, new() { Name = "逐字显示标题" });
        await Expect(typing).ToBeEnabledAsync();
        await typing.PressAsync("Space");
        await settings.GetByRole(AriaRole.Button, new() { Name = "深色预览" }).PressAsync("Enter");
        await settings.GetByRole(AriaRole.Button, new() { Name = "纯色背景" }).PressAsync("Enter");

        var preview = Page.GetByRole(AriaRole.Group, new() { Name = "组件预览" });
        await preview.GetByRole(AriaRole.Textbox, new() { Name = "标题文字" }).FillAsync("冬日海岸");
        await Expect(preview.GetByRole(AriaRole.Heading, new() { Level = 3 })).ToHaveAccessibleNameAsync("冬日海岸");

        var example = Page.GetByRole(AriaRole.Region, new() { Name = "交互示例" });
        var source = example.Locator("pre code");
        await Expect(source).ToContainTextAsync("@using Bzs.Blazor.Effects");
        await Expect(source).ToContainTextAsync("Alternate = true");
        await Expect(source).ToContainTextAsync("BzsEffectTextTreatment.Type");
        await Expect(source).ToContainTextAsync("BzsThemeMode.Dark");
        await Expect(source).ToContainTextAsync("BzsMaterial.Solid");

        var href = await index.GetByRole(AriaRole.Link, new() { Name = "查看源代码", Exact = true })
            .GetAttributeAsync("href");
        Assert.EndsWith("/src/Bzs.Blazor.Effects/Components/Composition", href);
        var audit = await Page.RunCatalogAxeAsync();
        Assert.DoesNotContain(audit.Violations, violation => violation.Impact is "critical" or "serious");
        AssertNoUnexpectedBrowserErrors("published Chinese effect reference");
    }
}
