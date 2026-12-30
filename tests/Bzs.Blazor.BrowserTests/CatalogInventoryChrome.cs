using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class CatalogUnavailableDestinationTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData("static", DemoDestinationUrls.Chinese)]
    [InlineData("static", DemoDestinationUrls.English)]
    [InlineData("server", DemoDestinationUrls.Chinese)]
    [InlineData("server", DemoDestinationUrls.English)]
    [InlineData("auto", DemoDestinationUrls.Chinese)]
    [InlineData("auto", DemoDestinationUrls.English)]
    public async Task UnavailableDestinationExplainsAndReturnsToTheCatalogInTheSelectedCulture(
        string route, string culture)
    {
        BeginBrowserGateTest($"{route}-{culture}");
        var chinese = culture == DemoDestinationUrls.Chinese;
        var headingText = chinese ? "找不到页面" : "Page not found";
        var url = server.Urls.RenderMode(route, culture);
        var response = await Page.GotoAsync(url);
        Assert.True(response is { Ok: true }, $"The static host fallback for {url} did not load.");

        var heading = Page.GetByRole(AriaRole.Heading, new() { Level = 1 });
        await heading.WaitForAsync(new() { Timeout = 60_000 });
        await Expect(heading).ToHaveTextAsync(headingText);
        await Expect(Page).ToHaveTitleAsync(chinese ? "找不到页面 - Bzs.Blazor" : "Not found - Bzs.Blazor");
        await Expect(Page).ToHaveURLAsync(url);
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", culture);

        var fallback = Page.GetByRole(AriaRole.Region, new() { Name = headingText, Exact = true });
        await Expect(fallback.GetByText("404", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(fallback.GetByText(chinese
            ? "请求的目录页面在此静态演示站点中不可用。"
            : "The requested catalog route is not available in this static demo.", new() { Exact = true }))
            .ToBeVisibleAsync();

        var returnLink = fallback.GetByRole(AriaRole.Link,
            new() { Name = chinese ? "返回目录概览" : "Return to the catalog overview", Exact = true });
        await returnLink.ClickAsync();
        await Expect(Page).ToHaveURLAsync(new Uri(response.Url, UriKind.Absolute).GetLeftPart(UriPartial.Authority)
            + $"/Bzs.Blazor/?culture={culture}");
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", culture);
        await Expect(heading).ToHaveTextAsync(
            chinese ? "为 Blazor 而生的紧凑组件库" : "A compact component library for Blazor");
        AssertNoUnexpectedBrowserErrors("the standalone fallback journey");
    }
}

public abstract partial class CatalogInventoryJourney
{
    [Theory]
    [InlineData(DemoDestinationUrls.Chinese)]
    [InlineData(DemoDestinationUrls.English)]
    public async Task CatalogChromeReachesEveryAvailableDestination(string culture)
    {
        BeginBrowserGateTest(culture);
        SetCulture(culture);
        Page.SetDefaultTimeout(StartupTimeout);
        var failures = new List<string>();
        var downloads = new FrameworkDownloads(Page, Urls.Root(culture));
        var entries = DemoCatalogChrome.GetSections(IncludesServerRenderModes)
            .SelectMany(section => section.Destinations).ToArray();
        var excluded = IncludesServerRenderModes
            ? Array.Empty<DemoCatalogDestination>()
            : [DemoCatalogDestinations.StaticSsr, DemoCatalogDestinations.InteractiveServer,
                DemoCatalogDestinations.InteractiveAuto];
        var available = typeof(DemoCatalogDestinations).GetProperties()
            .Where(property => property.PropertyType == typeof(DemoCatalogDestination))
            .Select(property => (DemoCatalogDestination)property.GetValue(null)!)
            .Except(excluded);
        Assert.Equal(available.Select(destination => destination.Id).Order(StringComparer.Ordinal),
            entries.Select(entry => entry.Destination.Id).Order(StringComparer.Ordinal));
        Assert.Equal(entries.Length, entries.Select(entry => Urls.To(entry.Destination, culture))
            .Distinct(StringComparer.OrdinalIgnoreCase).Count());

        await WarmCatalogAsync(culture);
        var actual = await Navigation.GetByRole(AriaRole.Link).EvaluateAllAsync<string[]>(
            "links => links.map(link => link.href)");
        // The brand link returns to the overview; the footer links to the current release and GitHub repository.
        var expected = entries.Select(entry => Urls.To(entry.Destination, culture))
            .Concat([
                Urls.Root(culture),
                Urls.To(DemoCatalogDestinations.Releases, culture),
                "https://github.com/Breezesea1/Bzs.Blazor",
            ]);
        Assert.Equal(expected.Order(StringComparer.Ordinal), actual.Order(StringComparer.Ordinal));

        foreach (var entry in entries)
        {
            var title = CatalogPageTitle(entry.Destination);
            await CheckAsync(failures, $"direct {entry.Destination.Id}", async () =>
            {
                try
                {
                    await OpenAsync(entry.Destination, title, culture);
                }
                finally
                {
                    await WaitForCatalogPageAsync(entry.Destination);
                    await downloads.FinishAsync();
                }
            });
        }

        foreach (var entry in entries)
        {
            var url = Urls.To(entry.Destination, culture);
            await CheckAsync(failures, $"navigation {entry.Destination.Id}", async () =>
            {
                try
                {
                    await FollowAsync(Named(Navigation, AriaRole.Link, entry.Name),
                        url, CatalogPageTitle(entry.Destination), culture);
                }
                finally
                {
                    await WaitForCatalogPageAsync(entry.Destination);
                    await downloads.FinishAsync();
                }
            });
            await CheckAsync(failures, $"axe {entry.Destination.Id}", () => AuditAsync(url));
        }

        failures.AddRange(downloads.Failures);
        FinishInventory(failures);
    }

    private async Task WarmCatalogAsync(string culture)
    {
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await OpenAsync(DemoCatalogDestinations.Overview, DemoText.Landing.HeroTitle, culture);
        await Expect(Page.GetByTestId("landing-page")).ToHaveAttributeAsync(
            "data-interactive", "true", new() { Timeout = StartupTimeout });
        // Interactive Auto can enable its server circuit before its background WASM download ends.
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle, new() { Timeout = StartupTimeout });
    }

    private async Task WaitForCatalogPageAsync(DemoCatalogDestination destination)
    {
        if (DemoCatalogDestinations.Runtimes.Contains(destination))
        {
            var counter = Main.GetByTestId($"render-mode-{destination.Route.Split('/')[^1]}-counter");
            if (destination == DemoCatalogDestinations.StaticSsr)
                await Expect(counter).ToBeDisabledAsync(new() { Timeout = CheckTimeout });
            else
                await Expect(counter).ToBeEnabledAsync(new() { Timeout = CheckTimeout });
        }
        else if (destination == DemoCatalogDestinations.MaterialLab)
        {
            await Expect(Main.GetByTestId("material-source")).ToBeEnabledAsync(new() { Timeout = CheckTimeout });
        }
        else if (destination == DemoCatalogDestinations.EffectsLab)
        {
            await Expect(Named(Main, AriaRole.Group, Localized("场景设置", "Scene settings"))
                .GetByRole(AriaRole.Combobox).First).ToBeEnabledAsync(new() { Timeout = CheckTimeout });
        }
        else if (destination == DemoCatalogDestinations.Productivity)
        {
            await Expect(Main.GetByTestId("productivity-workbench"))
                .ToHaveAttributeAsync("data-bzs-interactive", "true", new() { Timeout = CheckTimeout });
        }
        else if (destination == DemoCatalogDestinations.NavigationDrawer)
        {
            await Expect(Main.GetByTestId("navigation-drawer-showcase"))
                .ToHaveAttributeAsync("data-bzs-interactive", "true", new() { Timeout = CheckTimeout });
        }
        else if (destination == DemoCatalogDestinations.Icon)
        {
            await Expect(CopyButton).ToBeEnabledAsync(new() { Timeout = CheckTimeout });
        }

        var readyControl = destination.Id switch
        {
            "appointment" => Named(Main, AriaRole.Button, Localized("确认预约", "Confirm appointment")),
            "analysis-view" => Named(Main, AriaRole.Button, Localized("恢复示例视图", "Restore saved example")),
            "task-notifications" => Named(Main, AriaRole.Textbox, Localized("报表名称", "Report name")),
            "optical-edit" => Main.GetByLabel(Localized("玻璃材质", "Glass surfaces"), new() { Exact = true }),
            "guided-workspace" => Named(Main, AriaRole.Combobox, Localized("窗格布局", "Pane layout")),
            "batch-details" => Named(Main, AriaRole.Combobox, Localized("汇总方式", "Summary measure")),
            "resource-assignment" => Named(Main, AriaRole.Button, Localized("接受分配", "Accept assignment")),
            "design-system" => Named(Main, AriaRole.Combobox, Localized("示例配色", "Example theme")),
            "installation" or "quick-start" or "render-guide" or "upgrade" => Main.Locator("[data-copy-trigger]").First,
            "layout" => Main.Locator("#layout-drawer-toggle"),
            _ => null,
        };
        if (readyControl is not null)
            await Expect(readyControl).ToBeEnabledAsync(new() { Timeout = StartupTimeout });

        if (destination == DemoCatalogDestinations.Overview)
            await Expect(Main.GetByTestId("landing-page")).ToHaveAttributeAsync(
                "data-interactive", "true", new() { Timeout = StartupTimeout });

        var status = destination.Id switch
        {
            "forms" => Localized("交互运行时已就绪", "Interactive runtime ready"),
            "foundation" => DemoText.Foundation.RuntimeReady,
            "theme-foundation" => DemoText.ThemeFoundation.RuntimeReady,
            "feedback" => DemoText.Feedback.RuntimeReady,
            "tabs" => DemoText.Tabs.RuntimeReady,
            "overlays" => DemoText.Overlays.RuntimeReady,
            _ => null,
        };
        if (status is not null)
            await Expect(Main.GetByText(status, new() { Exact = true })).ToBeVisibleAsync(new() { Timeout = StartupTimeout });

        await Expect(Navigation).ToBeVisibleAsync(new() { Timeout = CheckTimeout });
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle, new() { Timeout = StartupTimeout });
    }

    private async Task FollowAsync(ILocator link, string url, string title, string culture)
    {
        await Expect(link).ToBeVisibleAsync(new() { Timeout = CheckTimeout });
        Assert.Equal(url, await link.EvaluateAsync<string>("anchor => anchor.href"));
        await link.ClickAsync(new() { Timeout = CheckTimeout });
        await AssertArrivalAsync(url, title, culture);
    }

    private static string CatalogPageTitle(DemoCatalogDestination destination) => destination.Id switch
    {
        "overview" => DemoText.Landing.HeroTitle,
        "theme-foundation" => DemoText.ThemeFoundation.Title,
        "foundation" => DemoText.Foundation.Title,
        "forms" => Localized("个人资料编辑器", "Profile editor"),
        "productivity" => Localized("操作工作台", "Operational workbench"),
        "feedback" => DemoText.Feedback.Title,
        "tabs" => DemoText.Tabs.Title,
        "overlays" => DemoText.Overlays.Title,
        "layout" => DemoText.Layout.Title,
        "navigation-drawer" => DemoText.NavigationDrawer.Title,
        "releases" => DemoText.Releases.Title,
        _ => DemoCatalogChrome.GetName(destination),
    };

    private async Task AuditAsync(string url)
    {
        await Expect(Page).ToHaveURLAsync(url, new() { Timeout = CheckTimeout });
        var audit = await Page.RunCatalogAxeAsync();
        var severe = audit.Violations.Where(violation => violation.Impact is "serious" or "critical")
            .Select(violation => $"{violation.Impact} {violation.Id}: "
                + string.Join(", ", violation.Nodes.Select(node => string.Join(" ", node.Target))));
        Assert.True(!severe.Any(), string.Join(Environment.NewLine, severe));
    }

    private static async Task CheckAsync(List<string> failures, string step, Func<Task> check)
    {
        try
        {
            await check();
        }
        catch (Exception exception) when (exception is Xunit.Sdk.XunitException or PlaywrightException or TimeoutException)
        {
            failures.Add($"{step}: {exception.Message}");
        }
    }

    private void FinishInventory(List<string> failures)
    {
        try
        {
            AssertNoUnexpectedBrowserErrors("the catalog inventory");
        }
        catch (Xunit.Sdk.XunitException exception)
        {
            failures.Add(exception.Message);
        }

        Assert.True(failures.Count == 0, string.Join(Environment.NewLine + Environment.NewLine, failures));
    }

    private static string Localized(string chinese, string english) =>
        DemoCulture.IsChinese(System.Globalization.CultureInfo.CurrentUICulture.Name) ? chinese : english;
}
