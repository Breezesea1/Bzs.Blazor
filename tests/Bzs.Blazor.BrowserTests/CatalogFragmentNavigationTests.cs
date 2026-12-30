using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ServerFragmentNavigationTests(DemoServerFixture server) : CatalogFragmentJourneys
{
    protected override DemoDestinationUrls Urls => server.Urls;

    [Theory]
    [InlineData(DemoDestinationUrls.Chinese, false)]
    [InlineData(DemoDestinationUrls.English, false)]
    [InlineData(DemoDestinationUrls.English, true)]
    public async Task AReferenceLinkKeepsFocusAcrossActivationUnlessTheReaderLeavesIt(string culture, bool leave)
    {
        BeginBrowserGateTest($"{culture}-{leave}");
        var chinese = culture == DemoDestinationUrls.Chinese;
        var paused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/_blazor/negotiate*", async route =>
        {
            paused.TrySetResult();
            await resume.Task;
            await route.ContinueAsync();
        }, new() { Times = 1 });
        var main = Page.GetByRole(AriaRole.Main);
        var link = main.GetByRole(AriaRole.Link, new() { Name = chinese ? "全部组件" : "All components", Exact = true });
        var dark = main.GetByRole(AriaRole.Button, new() { Name = chinese ? "深色预览" : "Dark preview", Exact = true });
        try
        {
            await Page.GotoAsync(Urls.To(ReferenceDirectory.Find("breadcrumbs")!.Destination, culture));
            await paused.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Expect(dark).ToBeDisabledAsync();
            await link.FocusAsync();
            await Expect(link).ToBeFocusedAsync();
            if (leave) await link.BlurAsync();
        }
        finally
        {
            resume.TrySetResult();
        }

        await Expect(dark).ToBeEnabledAsync();
        if (leave)
        {
            await Expect(link).Not.ToBeFocusedAsync();
        }
        else
        {
            await Expect(link).ToBeFocusedAsync(new() { Timeout = 2_000 });
            await Page.Keyboard.PressAsync("Enter");
            await Expect(Page).ToHaveURLAsync(Urls.To(DemoCatalogDestinations.Components, culture));
        }
        AssertNoUnexpectedBrowserErrors("Keyboard focus across reference activation");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StandaloneFragmentNavigationTests(StandaloneWebAssemblyFixture server) : CatalogFragmentJourneys
{
    protected override DemoDestinationUrls Urls => server.Urls;
}

public abstract class CatalogFragmentJourneys : BrowserGatePageTest
{
    protected abstract DemoDestinationUrls Urls { get; }

    [Theory]
    [InlineData(DemoDestinationUrls.Chinese, "breadcrumbs")]
    [InlineData(DemoDestinationUrls.English, "breadcrumbs")]
    [InlineData(DemoDestinationUrls.Chinese, "nav-item")]
    [InlineData(DemoDestinationUrls.English, "nav-item")]
    [InlineData(DemoDestinationUrls.Chinese, "nav-menu")]
    [InlineData(DemoDestinationUrls.English, "nav-menu")]
    [InlineData(DemoDestinationUrls.Chinese, "link")]
    [InlineData(DemoDestinationUrls.English, "link")]
    public async Task ReferenceLinksKeepTheComponentAndCulture(string culture, string slug)
    {
        BeginBrowserGateTest($"{culture}-{slug}");
        var chinese = culture == DemoDestinationUrls.Chinese;
        var example = slug switch
        {
            "breadcrumbs" => new Example(
                "面包屑", "Breadcrumbs",
                [new("工作区", "Workspace", "workspace")],
                "包含项目层级", "Include a project level", new("Orion", "Orion", "project")),
            "nav-item" => new Example(
                "导航项", "Navigation item",
                [new("本月", "This month", "this-month"), new("上月", "Last month", "last-month")]),
            "nav-menu" => new Example(
                "导航菜单", "Navigation menu",
                [new("销售", "Sales", "sales")],
                "显示更多目标", "Show another destination", new("费用", "Costs", "costs")),
            "link" => new Example(
                "链接", "Link",
                [new("查看摘要", "View summary", "chapter-a")],
                "跳到第二节", "Link to section two", new("查看明细", "View details", "chapter-b")),
            _ => throw new ArgumentOutOfRangeException(nameof(slug), slug, "Unknown navigation example.")
        };

        var destination = ReferenceDirectory.Find(slug)!.Destination;
        var address = Urls.WithRawQuery(destination, $"culture={culture}&sample=one%2Ftwo");
        var heading = chinese ? example.ChineseHeading : example.EnglishHeading;
        await Page.GotoAsync(address + "#example-settings");

        var preview = Page.GetByRole(AriaRole.Group, new()
        {
            Name = chinese ? "组件预览" : "Component preview",
            Exact = true,
        });

        foreach (var link in example.DefaultLinks)
        {
            await AssertFragmentLinkAsync(Link(preview, chinese ? link.Chinese : link.English),
                address, heading, link.Target);
        }

        if (example.AlternateLink is { } alternate)
        {
            var toggle = Page.GetByRole(AriaRole.Button, new()
            {
                Name = chinese ? example.ChineseSetting : example.EnglishSetting,
                Exact = true,
            });
            await Expect(toggle).ToBeEnabledAsync();
            await toggle.PressAsync("Space");
            await Expect(toggle).ToHaveAttributeAsync("aria-pressed", "true");
            await AssertFragmentLinkAsync(Link(preview, chinese ? alternate.Chinese : alternate.English),
                address, heading, alternate.Target);
        }
    }

    [Theory]
    [InlineData(DemoDestinationUrls.Chinese)]
    [InlineData(DemoDestinationUrls.English)]
    public Task LandingLinksKeepTheirSectionAndCulture(string culture)
    {
        BeginBrowserGateTest(culture);
        return AssertLandingHeroCtasReachTheirSectionsAsync(Urls, culture);
    }

    [Theory]
    [InlineData(DemoDestinationUrls.Chinese)]
    [InlineData(DemoDestinationUrls.English)]
    public async Task SkipLinkFollowsTheCurrentRoute(string culture)
    {
        BeginBrowserGateTest(culture);
        var chinese = culture == DemoDestinationUrls.Chinese;
        await Page.GotoAsync(Urls.To(ReferenceDirectory.Find("breadcrumbs")!.Destination, culture));
        var main = Page.GetByRole(AriaRole.Main);
        var heading = chinese ? "全部组件" : "All components";
        await Link(main, heading).PressAsync("Enter");

        var address = Urls.To(DemoCatalogDestinations.Components, culture);
        await Expect(Page).ToHaveURLAsync(address);
        await Expect(Heading(Page)).ToHaveTextAsync(heading);

        var skip = Page.GetByRole(AriaRole.Link, new()
        {
            Name = chinese ? "跳至目录内容" : "Skip to catalog content",
            Exact = true,
        });
        await AssertFragmentLinkAsync(skip, address, heading, "main-content");
        await Expect(main).ToBeFocusedAsync(new() { Timeout = 5_000 });
    }

    [Theory]
    [InlineData(DemoDestinationUrls.Chinese)]
    [InlineData(DemoDestinationUrls.English)]
    public async Task LayoutLinksKeepTheirSectionAndCulture(string culture)
    {
        BeginBrowserGateTest(culture);
        var chinese = culture == DemoDestinationUrls.Chinese;
        var address = Urls.To(DemoCatalogDestinations.Layout, culture);
        var heading = chinese ? "应用壳、栅格与堆叠" : "App Shell, Grid, and Stack";
        await Page.GotoAsync(address);
        await Expect(Heading(Page)).ToHaveTextAsync(heading);

        var navigation = Page.Locator("#layout-app-shell").GetByRole(AriaRole.Link);
        await Expect(navigation).ToHaveCountAsync(9);
        var addresses = await navigation.EvaluateAllAsync<string[]>("links => links.map(link => link.href)");
        string[] fragments = ["layout-app-shell", "layout-app-shell", "container-title", "grid-title",
            "divider-title", "layout-workbench", "layout-app-shell", "layout-app-shell", "layout-app-shell"];
        Assert.Equal(fragments.Select(fragment => address + "#" + fragment), addresses);

        var theme = Link(Page.Locator("#layout-app-shell"), chinese ? "主题基础" : "Theme foundation");
        await AssertFragmentLinkAsync(theme, address, heading, "container-title");
        var briefing = Page.GetByRole(AriaRole.Link, new()
        {
            Name = chinese ? "返回简报标题" : "Back to briefing heading",
            Exact = true,
        });
        await AssertFragmentLinkAsync(briefing, address, heading, "structure-surfaces");
    }

    private async Task AssertFragmentLinkAsync(ILocator link, string address, string heading, string fragment)
    {
        var copiedAddress = await link.EvaluateAsync<string>("link => link.href");
        var expected = address + "#" + fragment;
        await link.PressAsync("Enter");
        await Expect(Page).ToHaveURLAsync(expected, new() { Timeout = 5_000 });
        await Expect(Heading(Page)).ToHaveTextAsync(heading);
        await Expect(Page.Locator("#" + fragment)).ToBeInViewportAsync();

        Assert.Equal(expected, copiedAddress);
        var opened = await Context.NewPageAsync();
        try
        {
            await opened.GotoAsync(copiedAddress);
            await Expect(opened).ToHaveURLAsync(expected);
            await Expect(Heading(opened)).ToHaveTextAsync(heading);
            await Expect(opened.Locator("#" + fragment)).ToBeVisibleAsync();
        }
        finally
        {
            await opened.CloseAsync();
        }
    }

    private static ILocator Heading(IPage page) => page.GetByRole(AriaRole.Heading, new() { Level = 1 });
    private static ILocator Link(ILocator scope, string name) =>
        scope.GetByRole(AriaRole.Link, new() { Name = name, Exact = true });

    private sealed record Example(
        string ChineseHeading, string EnglishHeading, ExampleLink[] DefaultLinks,
        string? ChineseSetting = null, string? EnglishSetting = null, ExampleLink? AlternateLink = null);

    private sealed record ExampleLink(string Chinese, string English, string Target);
}
