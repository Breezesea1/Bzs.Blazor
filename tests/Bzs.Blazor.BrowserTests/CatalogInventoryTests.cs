using System.Globalization;
using Bzs.Blazor.Site.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class CatalogInventoryServerTests(DemoServerFixture server) : CatalogInventoryJourney
{
    protected override DemoDestinationUrls Urls => server.Urls;
    protected override bool IncludesServerRenderModes => true;
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class CatalogInventoryStandaloneTests(StandaloneWebAssemblyFixture server) : CatalogInventoryJourney
{
    protected override DemoDestinationUrls Urls => server.Urls;
    protected override bool IncludesServerRenderModes => false;
}

public abstract partial class CatalogInventoryJourney : BrowserGatePageTest
{
    private const float CheckTimeout = 8_000;
    private const float StartupTimeout = 60_000;
    protected abstract DemoDestinationUrls Urls { get; }
    protected abstract bool IncludesServerRenderModes { get; }

    private ILocator Main => Page.GetByRole(AriaRole.Main);
    private ILocator Heading => Main.GetByRole(AriaRole.Heading, new() { Level = 1 });
    private ILocator Navigation => Page.GetByRole(AriaRole.Navigation,
        new() { Name = DemoText.Chrome.NavigationAccessibleName, Exact = true });

    [Theory]
    [InlineData(DemoDestinationUrls.Chinese)]
    [InlineData(DemoDestinationUrls.English)]
    public async Task IndexListsEveryPublicComponentExactlyOnce(string culture)
    {
        BeginBrowserGateTest(culture);
        SetCulture(culture);
        Page.SetDefaultTimeout(StartupTimeout);
        var downloads = new FrameworkDownloads(Page, Urls.Root(culture));
        await OpenAsync(DemoCatalogDestinations.Components, DemoText.Chrome.AllComponents, culture);
        await Expect(Navigation).ToBeVisibleAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle, new() { Timeout = StartupTimeout });
        await downloads.FinishAsync();
        await AssertIndexAsync(culture);
        var target = culture == DemoDestinationUrls.Chinese ? DemoDestinationUrls.English : DemoDestinationUrls.Chinese;
        var language = Page.GetByRole(AriaRole.Radiogroup,
            new() { Name = DemoText.Chrome.LanguageSwitcherAccessibleName, Exact = true });
        await language.GetByText(target == DemoDestinationUrls.English ? "English" : "中文", new() { Exact = true })
            .ClickAsync();
        SetCulture(target);
        await AssertArrivalAsync(Urls.To(DemoCatalogDestinations.Components, target), DemoText.Chrome.AllComponents, target,
            StartupTimeout);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle, new() { Timeout = StartupTimeout });
        await downloads.FinishAsync();
        await AssertIndexAsync(target);
        Assert.Empty(downloads.Failures);
        AssertNoUnexpectedBrowserErrors("the component index");
    }

    private async Task AssertIndexAsync(string culture)
    {
        var expectedComponents = new[] { typeof(BzsButton).Assembly, typeof(Effects.BzsHalo).Assembly }
            .SelectMany(assembly => assembly.GetExportedTypes())
            .Where(type => !type.IsAbstract && typeof(IComponent).IsAssignableFrom(type)
                && type.Name.StartsWith("Bzs", StringComparison.Ordinal))
            .Select(type => type.Name.Split('`')[0]).Order(StringComparer.Ordinal).ToArray();
        var references = ReferenceDirectory.All.ToDictionary(entry => entry.ComponentName, entry => entry.Destination);
        references.Add(nameof(BzsIcon), DemoCatalogDestinations.Icon);
        Assert.Equal(expectedComponents, references.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(references.Count, references.Values.Select(destination => destination.Route)
            .Distinct(StringComparer.OrdinalIgnoreCase).Count());

        var links = Main.GetByRole(AriaRole.Link);
        var actual = await links.EvaluateAllAsync<string[][]>(
            "links => links.map(link => [link.querySelector('code')?.textContent.trim(), link.href])");
        Assert.Equal(expectedComponents, actual.Select(link => link[0]).Order(StringComparer.Ordinal));
        foreach (var link in actual)
            Assert.Equal(Urls.To(references[link[0]], culture), link[1]);
    }

    private async Task OpenAsync(DemoCatalogDestination destination, string title, string culture)
    {
        var url = Urls.To(destination, culture);
        var response = await Page.GotoAsync(url);
        Assert.True(response is { Ok: true }, $"GET {url} returned {response?.Status}.");
        await Heading.WaitForAsync(new() { Timeout = StartupTimeout });
        await AssertArrivalAsync(url, title, culture);
    }

    private async Task AssertArrivalAsync(string url, string title, string culture, float headingTimeout = CheckTimeout)
    {
        await Expect(Page).ToHaveURLAsync(url, new() { Timeout = CheckTimeout });
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", culture, new() { Timeout = CheckTimeout });
        Assert.Equal(new Uri(Urls.Root()).GetLeftPart(UriPartial.Path),
            await Page.EvaluateAsync<string>("document.baseURI"));
        await Expect(Heading).ToHaveTextAsync(title, new() { Timeout = headingTimeout });
    }

    private static void SetCulture(string culture) =>
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
}
