using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class CatalogGuideTests(DemoServerFixture server) : GuideJourneys
{
    [Theory]
    [InlineData(null)]
    [InlineData(DemoDestinationUrls.English)]
    public Task ServerGuides(string? culture) => CheckGuideAsync(server.Urls, culture, full: true);

    [Theory]
    [InlineData(null)]
    [InlineData(DemoDestinationUrls.English)]
    public Task ServerDesignReference(string? culture) => CheckDesignAsync(server.Urls, culture);
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StandaloneCatalogGuideTests(StandaloneWebAssemblyFixture server) : GuideJourneys
{
    [Theory]
    [InlineData(null)]
    [InlineData(DemoDestinationUrls.English)]
    public Task StaticHostGuides(string? culture) => CheckGuideAsync(server.Urls, culture, full: false);

    [Theory]
    [InlineData(null)]
    [InlineData(DemoDestinationUrls.English)]
    public Task StaticHostDesignReference(string? culture) => CheckDesignAsync(server.Urls, culture);
}

public abstract class GuideJourneys : BrowserGatePageTest
{
    protected async Task CheckGuideAsync(DemoDestinationUrls urls, string? culture, bool full)
    {
        var zh = culture is null;
        BeginBrowserGateTest(culture ?? "zh-Hans");
        await Page.GotoAsync(urls.To(DemoCatalogDestinations.Installation, culture));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(zh ? "安装" : "Installation");
        var guide = Page.GetByRole(AriaRole.Main);
        await Expect(guide.Locator("pre[aria-label=CLI]").First).ToContainTextAsync($"Bzs.Blazor --version {DemoReleases.LatestVersion}");
        await Expect(guide.Locator("pre[aria-label=CLI]").Last).ToContainTextAsync($"Bzs.Blazor.Effects --version {DemoReleases.LatestVersion}");
        await Expect(guide.Locator("pre[aria-label=URL]")).ToHaveTextAsync(urls.To(DemoCatalogDestinations.Installation, culture));
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await guide.GetByRole(AriaRole.Link, new() { Name = zh ? "快速上手" : "Quick start", Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(DemoCatalogDestinations.QuickStart, culture));
        var app = Page.GetByTestId("first-draft");
        var submit = app.GetByRole(AriaRole.Button, new() { Name = zh ? "保存草稿" : "Save draft" });
        await Expect(submit).ToBeEnabledAsync();
        var title = app.GetByRole(AriaRole.Textbox, new() { Name = zh ? "项目名称" : "Project name" });
        await title.FillAsync("银河 314");
        await title.PressAsync("Tab");
        await Expect(submit).ToBeFocusedAsync();
        await submit.PressAsync("Enter");
        await Expect(app.GetByRole(AriaRole.Status)).ToHaveTextAsync("银河 314");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.GotoAsync(urls.To(DemoCatalogDestinations.RenderGuide, culture));
        await Expect(Page.GetByTestId("guide-runtimes").GetByRole(AriaRole.Link)).ToHaveCountAsync(full ? 4 : 1);
        if (!full) await Expect(guide.GetByRole(AriaRole.Note)).ToContainTextAsync("WebAssembly");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await guide.GetByRole(AriaRole.Link, new() { Name = zh ? "版本发布" : "Releases", Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(DemoCatalogDestinations.Releases, culture));
        await Expect(Page.GetByTestId("releases-page")).ToContainTextAsync(zh ? "预览版" : "Preview release");
        var name = zh ? "从 0.7.0 升级" : "Upgrade from 0.7.0";
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.GetByTestId("releases-page").GetByRole(AriaRole.Link, new() { Name = name }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(DemoCatalogDestinations.Upgrade, culture));
        await Expect(guide.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(name);
        foreach (var term in new[] { "BzsButtonVariant.Danger", "BzsSize", "BzsSeverity", "BzsGridQuery", "BzsGridSelection", "BzsGridLayout", "BzsThemeDepth", "Bzs.Blazor.Effects" })
            await Expect(guide).ToContainTextAsync(term);
        await Expect(guide).ToContainTextAsync(zh ? "恢复默认布局" : "Restore the default layout");
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await guide.GetByRole(AriaRole.Link, new() { Name = zh ? "快速上手" : "Quick start" }).ClickAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.GetByRole(AriaRole.Article).GetByRole(AriaRole.Link, new() { Name = name }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(DemoCatalogDestinations.Upgrade, culture));
        AssertNoUnexpectedBrowserErrors("getting started");
    }

    protected async Task CheckDesignAsync(DemoDestinationUrls urls, string? culture)
    {
        var zh = culture is null;
        BeginBrowserGateTest(culture ?? "zh-Hans");
        var page = DemoCatalogDestinations.DesignSystem;
        await Page.GotoAsync(urls.To(page, culture, fragment: "design-depth"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(zh ? "设计系统" : "Design system");
        var sections = Page.GetByTestId("design-nav").GetByRole(AriaRole.Link);
        await Expect(sections).ToHaveCountAsync(4);
        foreach (var link in await sections.AllAsync())
        {
            var href = await link.GetAttributeAsync("href");
            var fragment = new Uri(new Uri(Page.Url), href!).Fragment;
            Assert.NotEmpty(fragment);
            Assert.Equal(urls.To(page, culture, fragment: fragment[1..]), new Uri(new Uri(Page.Url), href!).AbsoluteUri);
            await Expect(Page.Locator(fragment)).ToHaveCountAsync(1);
        }
        var theme = Page.GetByRole(AriaRole.Combobox, new() { Name = zh ? "示例配色" : "Example theme" });
        await Expect(theme).ToBeEnabledAsync();
        var sample = Page.GetByTestId("size-preview").GetByRole(AriaRole.Button);
        await Expect(sample).ToHaveCountAsync(5);
        await Expect(sample.Nth(2)).ToHaveCSSAsync("min-height", "36px");
        await theme.SelectOptionAsync("Dark");
        await Expect(sample.Nth(2)).ToHaveCSSAsync("background-color", "rgb(169, 162, 255)");
        var density = Page.GetByRole(AriaRole.Combobox, new() { Name = zh ? "示例密度" : "Example density" });
        await density.SelectOptionAsync("Comfortable");
        await Expect(sample.Nth(2)).ToHaveCSSAsync("min-height", "44px");
        var trigger = Page.GetByRole(AriaRole.Button, new() { Name = zh ? "查看模态层" : "Inspect modal" });
        await trigger.PressAsync("Enter");
        var dialog = Page.GetByRole(AriaRole.Dialog);
        await Expect(dialog).ToHaveCSSAsync("color-scheme", "dark");
        await dialog.GetByRole(AriaRole.Button).First.PressAsync("Escape");
        await Expect(trigger).ToBeFocusedAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await Page.GetByTestId("design-material").ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(DemoCatalogDestinations.MaterialLab, culture));
        await Expect(Page.GetByTestId("material-editor").GetByRole(AriaRole.Textbox)).ToBeEnabledAsync();
        AssertNoUnexpectedBrowserErrors("design reference");
    }
}
