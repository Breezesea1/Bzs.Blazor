using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class LegacyCatalogCultureTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData("zh-Hans", "静态 SSR", "静态服务器渲染", "交互不可用", "工作项")]
    [InlineData("en-US", "Static SSR", "Static server rendering", "Interaction unavailable", "Work item")]
    public async Task StaticWorkbenchDescribesItsUnavailableInteractionInTheSelectedLanguage(
        string culture, string heading, string runtime, string unavailable, string field)
    {
        BeginBrowserGateTest(culture);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.StaticSsr, culture));

        await Expect(Page).ToHaveTitleAsync($"{heading} - Bzs.Blazor");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = heading })).ToBeVisibleAsync();
        await Expect(Page.GetByText(runtime, new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = unavailable })).ToBeDisabledAsync();
        await Expect(Page.GetByRole(AriaRole.Textbox, new() { Name = field })).ToBeDisabledAsync();
    }

    [Theory]
    [InlineData("server", "zh-Hans", "交互式服务器", "交互次数：0", "交互次数：1")]
    [InlineData("webassembly", "zh-Hans", "交互式 WebAssembly", "交互次数：0", "交互次数：1")]
    [InlineData("auto", "zh-Hans", "交互式自动", "交互次数：0", "交互次数：1")]
    [InlineData("server", "en-US", "Interactive Server", "Interaction count: 0", "Interaction count: 1")]
    [InlineData("webassembly", "en-US", "Interactive WebAssembly", "Interaction count: 0", "Interaction count: 1")]
    [InlineData("auto", "en-US", "Interactive Auto", "Interaction count: 0", "Interaction count: 1")]
    public async Task InteractiveWorkbenchReportsAnActionInTheSelectedLanguage(
        string mode, string culture, string heading, string initial, string incremented)
    {
        BeginBrowserGateTest($"{mode}-{culture}");
        await Page.GotoAsync(server.Urls.RenderMode(mode, culture));

        await Expect(Page).ToHaveTitleAsync($"{heading} - Bzs.Blazor");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = heading })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Button, new() { Name = initial, Exact = true }).ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = incremented, Exact = true })).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("zh-Hans", "个人资料编辑器", "交互运行时已就绪", "姓名", "验证个人资料", "请输入姓名。", "个人资料验证通过。")]
    [InlineData("en-US", "Profile editor", "Interactive runtime ready", "Full name", "Validate profile", "Enter a full name.", "Profile checks passed.")]
    public async Task ProfileValidationFollowsTheSelectedLanguage(
        string culture, string heading, string readiness, string field, string submit, string error, string success)
    {
        BeginBrowserGateTest(culture);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, culture));

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = heading })).ToBeVisibleAsync();
        await Expect(Page.GetByText(readiness, new() { Exact = true })).ToBeVisibleAsync();
        var name = Page.GetByRole(AriaRole.Textbox, new() { Name = field, Exact = true });
        var validate = Page.GetByRole(AriaRole.Button, new() { Name = submit });
        await name.FillAsync(string.Empty);
        await validate.ClickAsync();
        await Expect(Page.GetByText(error, new() { Exact = true })).ToBeVisibleAsync();

        await name.FillAsync("Alicia Santos");
        await validate.ClickAsync();
        await Expect(Page.GetByText(success, new() { Exact = true })).ToBeVisibleAsync();
    }

    [Theory]
    [InlineData("zh-Hans", "操作工作台", "打开审核操作", "标为就绪", "审核已标为就绪。")]
    [InlineData("en-US", "Operational workbench", "Open review actions", "Mark ready", "Review marked ready.")]
    public async Task ReviewMenuReportsTheSelectedActionInTheSelectedLanguage(
        string culture, string heading, string trigger, string action, string status)
    {
        BeginBrowserGateTest(culture);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Productivity, culture));

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1, Name = heading })).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");
        var button = Page.GetByRole(AriaRole.Button, new() { Name = trigger });
        await button.PressAsync("ArrowDown");
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = action }).ClickAsync();
        await Expect(Page.GetByText(status, new() { Exact = true })).ToBeVisibleAsync();
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StandaloneLegacyCatalogCultureTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task ChangingProfileLanguageRetainsTheStandaloneAddressAndValidation()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.Chinese));

        await Expect(Page.GetByText("交互运行时已就绪", new() { Exact = true })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Textbox, new() { Name = "姓名", Exact = true }).FillAsync(string.Empty);
        await Page.GetByRole(AriaRole.Button, new() { Name = "验证个人资料", Exact = true }).ClickAsync();
        await Expect(Page.GetByText("请输入姓名。", new() { Exact = true })).ToBeVisibleAsync();

        var language = Page.GetByRole(AriaRole.Radiogroup, new() { Name = "目录语言", Exact = true });
        await language.GetByText("English", new() { Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Textbox, new() { Name = "Full name", Exact = true })).ToBeVisibleAsync();
    }
}
