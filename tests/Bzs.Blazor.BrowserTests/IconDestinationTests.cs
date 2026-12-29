using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class IconDestinationTests(DemoServerFixture server) : IconDestinationJourney
{
    [Fact]
    public Task IconReferenceWorksInTheServerCatalog() => AssertIconJourneyAsync(server.Urls);

    [Fact]
    public async Task ServerDirectRequestRendersReadableMarkupBeforeInteractivity()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new() { JavaScriptEnabled = false });
        var response = await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Icon));

        Assert.True(response?.Ok);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "图标", Level = 1 })).ToBeVisibleAsync();
        var playground = page.GetByRole(AriaRole.Region, new() { Name = "图标试用" });
        await Expect(playground.GetByRole(AriaRole.Img, new() { Name = "信息" })).ToBeVisibleAsync();
        await Expect(playground.Locator("pre code")).ToContainTextAsync("BzsIcons.Info");
        await Expect(playground.GetByRole(AriaRole.Button, new() { Name = "复制 Razor" })).ToBeDisabledAsync();
        await Expect(page.GetByRole(AriaRole.Rowheader, new() { Name = "AccessibleName" })).ToBeVisibleAsync();
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class StandaloneIconDestinationTests(StandaloneWebAssemblyFixture server) : IconDestinationJourney
{
    [Fact]
    public Task IconReferenceWorksUnderTheStandaloneBasePath() => AssertIconJourneyAsync(server.Urls);
}

public abstract class IconDestinationJourney : BrowserGatePageTest
{
    protected async Task AssertIconJourneyAsync(DemoDestinationUrls urls)
    {
        BeginBrowserGateTest();
        var mayReadClipboard = Context.Browser?.BrowserType.Name == "chromium";
        if (mayReadClipboard)
        {
            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        }

        var destination = DemoCatalogDestinations.Icon;
        var englishUrl = urls.To(destination, DemoDestinationUrls.English);
        var response = await Page.GotoAsync(urls.To(destination));
        Assert.True(response?.Ok);
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", "zh-Hans");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "图标", Level = 1 })).ToBeVisibleAsync();
        var zhPlayground = Page.GetByRole(AriaRole.Region, new() { Name = "图标试用" });
        var zhIcon = zhPlayground.GetByRole(AriaRole.Img, new() { Name = "信息" });
        await Expect(zhIcon).ToBeVisibleAsync();
        await Expect(zhPlayground.GetByRole(AriaRole.Button, new() { Name = "复制 Razor" })).ToBeEnabledAsync();
        await AssertSizeScaleAsync(zhPlayground, zhIcon, "图标尺寸");
        await AssertCopiedAsync(zhPlayground, "复制 Razor", "已复制 Razor。",
            "<BzsIcon Icon=\"BzsIcons.Info\" AccessibleName=\"信息\" Size=\"BzsSize.Large\" />", mayReadClipboard);

        var language = Page.GetByRole(AriaRole.Radiogroup, new() { Name = "目录语言" });
        await language.GetByText("English", new() { Exact = true }).ClickAsync();

        await Expect(Page).ToHaveURLAsync(englishUrl);
        await Expect(Page.Locator("html")).ToHaveAttributeAsync("lang", "en-US");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Icon", Level = 1 })).ToBeVisibleAsync();
        var playground = Page.GetByRole(AriaRole.Region, new() { Name = "Icon playground" });
        var copy = playground.GetByRole(AriaRole.Button, new() { Name = "Copy Razor" });
        await Expect(copy).ToBeEnabledAsync();

        var glyph = playground.GetByRole(AriaRole.Combobox, new() { Name = "Glyph" });
        await glyph.ClickAsync();
        await Page.GetByRole(AriaRole.Option, new() { Name = "Calendar", Exact = true }).ClickAsync();
        var preview = playground.GetByRole(AriaRole.Group, new() { Name = "Icon preview" });
        await Expect(preview.GetByRole(AriaRole.Img, new() { Name = "Calendar" })).ToBeVisibleAsync();

        var name = playground.GetByRole(AriaRole.Textbox, new() { Name = "Accessible name" });
        await name.FillAsync("Delivery calendar");

        var icon = preview.GetByRole(AriaRole.Img, new() { Name = "Delivery calendar" });
        await AssertSizeScaleAsync(playground, icon, "Icon size");
        await Expect(icon).ToHaveAttributeAsync("focusable", "false");
        const string expectedRazor = "<BzsIcon Icon=\"BzsIcons.Calendar\" AccessibleName=\"Delivery calendar\" Size=\"BzsSize.Large\" />";
        await AssertCopiedAsync(playground, "Copy Razor", "Razor copied.", expectedRazor, mayReadClipboard);

        var lightStroke = await icon.EvaluateAsync<string>("glyph => getComputedStyle(glyph).stroke");
        var theme = Page.GetByRole(AriaRole.Group, new() { Name = "Catalog theme", Exact = true });
        await theme.GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true }).ClickAsync();
        await Expect(icon).Not.ToHaveCSSAsync("stroke", lightStroke);
        await Expect(playground.Locator("pre code")).ToHaveTextAsync(expectedRazor);

        await playground.GetByRole(AriaRole.Radiogroup, new() { Name = "Icon purpose" })
            .GetByText("Decorative", new() { Exact = true }).ClickAsync();
        await Expect(preview.GetByRole(AriaRole.Img)).ToHaveCountAsync(0);
        const string decorativeRazor = "<BzsIcon Icon=\"BzsIcons.Calendar\" Size=\"BzsSize.Large\" />";
        await Expect(playground.Locator("pre code")).ToHaveTextAsync(decorativeRazor);
        await Expect(playground.GetByRole(AriaRole.Status)).ToBeEmptyAsync();

        await Page.EvaluateAsync("""
            () => {
                Object.defineProperty(navigator, "clipboard", { value: undefined });
                document.execCommand = () => false;
            }
            """);
        await copy.ClickAsync();
        await Expect(playground.GetByRole(AriaRole.Status)).ToHaveTextAsync(
            "Clipboard access is unavailable. Select the code to copy it manually.");
        await Expect(playground.Locator("pre code")).ToHaveTextAsync(decorativeRazor);

        var main = Page.GetByRole(AriaRole.Main);
        await Expect(main.GetByRole(AriaRole.Heading, new() { Name = "Keyboard and accessibility" })).ToBeVisibleAsync();
        await Expect(main.GetByRole(AriaRole.Link, new() { Name = "View source" })).ToHaveAttributeAsync(
            "href", "https://github.com/Breezesea1/Bzs.Blazor/tree/main/src/Bzs.Blazor/Components/Icon");

        await Page.SetViewportSizeAsync(320, 844);
        await Expect(copy).ToBeVisibleAsync();
        Assert.True(await Page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth <= window.innerWidth"));
        await Page.SetViewportSizeAsync(1280, 900);

        await main.GetByRole(AriaRole.Region, new() { Name = "Related components" })
            .GetByRole(AriaRole.Link, new() { Name = "Feedback", Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(DemoCatalogDestinations.Feedback, DemoDestinationUrls.English));

        var navigation = Page.GetByRole(AriaRole.Navigation, new() { Name = "Bzs.Blazor catalog", Exact = true });
        await navigation.GetByRole(AriaRole.Link, new() { Name = "Icon", Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(englishUrl);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Icon", Level = 1 })).ToBeVisibleAsync();
    }

    private async Task AssertSizeScaleAsync(ILocator playground, ILocator icon, string sizeLabel)
    {
        var sizes = playground.GetByRole(AriaRole.Radiogroup, new() { Name = sizeLabel });
        var code = playground.Locator("pre code");
        foreach (var (pixels, size) in new[] { (16, "Small"), (20, "Medium"), (24, "Large") })
        {
            await sizes.GetByText($"{pixels} px", new() { Exact = true }).ClickAsync();
            await Expect(icon).ToHaveCSSAsync("width", $"{pixels}px");
            await Expect(icon).ToHaveCSSAsync("height", $"{pixels}px");
            await Expect(code).ToContainTextAsync($"Size=\"BzsSize.{size}\"");
        }
    }

    private async Task AssertCopiedAsync(
        ILocator playground, string copyLabel, string status, string expectedRazor, bool mayReadClipboard)
    {
        await Expect(playground.Locator("pre code")).ToHaveTextAsync(expectedRazor);
        await playground.GetByRole(AriaRole.Button, new() { Name = copyLabel }).ClickAsync();
        await Expect(playground.GetByRole(AriaRole.Status)).ToHaveTextAsync(status);
        if (mayReadClipboard)
        {
            Assert.Equal(expectedRazor, await Page.EvaluateAsync<string>("() => navigator.clipboard.readText()"));
        }
    }
}
