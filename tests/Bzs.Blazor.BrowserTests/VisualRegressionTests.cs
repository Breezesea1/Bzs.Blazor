using Bzs.Blazor.Site.Client;
using System.Security.Cryptography;
using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class VisualRegressionTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task FoundationLightDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync(
            "Interactive runtime ready",
            new() { Timeout = InteractiveReadinessTimeout });

        await AssertMatchesBaselineAsync("foundation-light-desktop.png");
    }

    [Fact]
    public async Task FoundationDarkDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Status)).ToContainTextAsync(
            "Interactive runtime ready",
            new() { Timeout = InteractiveReadinessTimeout });
        var theme = Page.GetByTestId("foundation-theme");
        await theme.GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true }).ClickAsync();
        await Expect(theme).ToHaveAttributeAsync("data-bzs-theme", "dark");

        await AssertMatchesBaselineAsync("foundation-dark-desktop.png");
    }

    [Fact]
    public async Task TabsLightMobileMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(390, 844);
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Tabs, DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("tabs-runtime-status")).ToHaveTextAsync(
            "Interactive runtime ready",
            new() { Timeout = InteractiveReadinessTimeout });

        await AssertMatchesBaselineAsync("tabs-light-mobile.png");
    }

    [Fact]
    public async Task AutoCatalogDarkMobileMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(390, 844);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(server.Urls.RenderMode("auto", DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("render-mode-auto-runtime-readiness"))
            .ToHaveTextAsync(
                "Interactive runtime ready",
                new() { Timeout = InteractiveReadinessTimeout });
        var theme = Page.GetByTestId("render-mode-auto-theme");
        await theme.GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true }).ClickAsync();
        await Expect(theme).ToHaveAttributeAsync("data-bzs-theme", "dark");

        await AssertMatchesBaselineAsync("auto-dark-mobile.png");
    }

    [Fact]
    public async Task ProductivityLightDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Productivity, DemoDestinationUrls.English));
        await Expect(Page.GetByRole(AriaRole.Table, new() { Name = "Review queue" })
            .Locator("tbody tr")).ToHaveCountAsync(5);

        await AssertMatchesBaselineAsync("productivity-light-desktop.png");
    }

    [Fact]
    public async Task LandingChineseLightDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await PrepareLandingVisualAsync();
        await Page.GotoAsync(server.Urls.Root());
        await Expect(Page.GetByTestId("landing-page")).ToHaveAttributeAsync(
            "data-interactive",
            "true",
            new() { Timeout = InteractiveReadinessTimeout });

        await AssertMatchesBaselineAsync("landing-zh-hans-light-desktop.png", "目录语言");
    }

    [Fact]
    public async Task LandingChineseDarkDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await PrepareLandingVisualAsync();
        await Page.GotoAsync(server.Urls.Root());
        await Expect(Page.GetByTestId("landing-page")).ToHaveAttributeAsync(
            "data-interactive",
            "true",
            new() { Timeout = InteractiveReadinessTimeout });
        var themeSwitch = Page.GetByRole(AriaRole.Group, new() { Name = "目录主题", Exact = true });
        await themeSwitch.GetByRole(AriaRole.Button, new() { Name = "深色", Exact = true }).ClickAsync();
        await Expect(Page.GetByTestId("demo-global-theme-provider"))
            .ToHaveAttributeAsync("data-bzs-theme", "dark");

        await AssertMatchesBaselineAsync("landing-zh-hans-dark-desktop.png", "目录语言");
    }

    [Fact]
    public async Task LandingEnglishLightDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await PrepareLandingVisualAsync();
        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("landing-page")).ToHaveAttributeAsync(
            "data-interactive",
            "true",
            new() { Timeout = InteractiveReadinessTimeout });

        await AssertMatchesBaselineAsync("landing-en-us-light-desktop.png");
    }

    [Fact]
    public async Task LandingEnglishDarkDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await PrepareLandingVisualAsync();
        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("landing-page")).ToHaveAttributeAsync(
            "data-interactive",
            "true",
            new() { Timeout = InteractiveReadinessTimeout });
        var themeSwitch = Page.GetByRole(AriaRole.Group, new() { Name = "Catalog theme", Exact = true });
        await themeSwitch.GetByRole(AriaRole.Button, new() { Name = "Dark", Exact = true }).ClickAsync();
        await Expect(Page.GetByTestId("demo-global-theme-provider"))
            .ToHaveAttributeAsync("data-bzs-theme", "dark");

        await AssertMatchesBaselineAsync("landing-en-us-dark-desktop.png");
    }

    [Fact]
    public async Task OpenSelectPanelLightDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync(
            new() { Timeout = InteractiveReadinessTimeout });

        await SetFixedDeliveryDateAsync();
        var workspace = Page.GetByRole(AriaRole.Combobox, new() { Name = "Workspace" });
        await workspace.ClickAsync();
        await Expect(workspace).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Page.GetByRole(AriaRole.Listbox, new() { Name = "Workspace" })).ToBeVisibleAsync();

        await AssertMatchesBaselineAsync("forms-select-panel-light-desktop.png", blurActiveElement: false);
    }

    [Fact]
    public async Task OpenCalendarLightDesktopMatchesBaseline()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 900);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready")).ToBeVisibleAsync(
            new() { Timeout = InteractiveReadinessTimeout });

        var deliveryDate = await SetFixedDeliveryDateAsync();

        await deliveryDate.ClickAsync();
        await Expect(deliveryDate).ToHaveAttributeAsync("aria-expanded", "true");
        await Expect(Page.Locator("[data-bzs-date-picker-panel='true']")).ToBeVisibleAsync();

        await AssertMatchesBaselineAsync("forms-calendar-light-desktop.png", blurActiveElement: false);
    }

    private async Task<ILocator> SetFixedDeliveryDateAsync()
    {
        // The field is visible behind the workspace list too. Both captures need a stable
        // value and a calendar month that cannot include today's marker.
        var deliveryDate = Page.GetByRole(AriaRole.Combobox, new() { Name = "Delivery date" });
        await deliveryDate.FillAsync("6/15/2020");
        await deliveryDate.PressAsync("Enter");
        await Expect(deliveryDate).ToHaveValueAsync("6/15/2020");
        return deliveryDate;
    }

    private async Task PrepareLandingVisualAsync()
    {
        await Page.EmulateMediaAsync(new()
        {
            ColorScheme = ColorScheme.Light,
            ReducedMotion = ReducedMotion.Reduce,
        });
        await Page.AddInitScriptAsync("localStorage.removeItem('bzs-demo-theme-mode')");
    }

    private async Task AssertMatchesBaselineAsync(
        string fileName,
        string languageSwitcherAccessibleName = "Catalog language",
        bool blurActiveElement = true)
    {
        await Expect(Page.GetByRole(
            AriaRole.Radiogroup,
            new() { Name = languageSwitcherAccessibleName, Exact = true })).ToBeVisibleAsync();

        // A new browser context has one unread announcement. The catalog shell
        // loads its read state independently of the page's interactive marker.
        await Expect(Page.GetByTestId("demo-release-announcement").GetByText("1", new() { Exact = true }))
            .ToBeVisibleAsync(new() { Timeout = InteractiveReadinessTimeout });

        // An open anchored surface holds focus, and blurring it would close the surface, so a
        // capture of an open panel keeps its focus ring rather than losing the panel.
        if (blurActiveElement)
        {
            await Page.EvaluateAsync(
                "() => document.activeElement instanceof HTMLElement && document.activeElement.blur()");
        }

        var repositoryRoot = RepositoryLayout.Root;
        var baselineDirectory = Path.Combine(
            repositoryRoot,
            "tests",
            "Bzs.Blazor.BrowserTests",
            "VisualBaselines");
        var baselinePath = Path.Combine(baselineDirectory, fileName);
        var actual = await Page.ScreenshotAsync(new PageScreenshotOptions
        {
            FullPage = true,
            Animations = ScreenshotAnimations.Disabled,
            Caret = ScreenshotCaret.Hide,
            Scale = ScreenshotScale.Css,
        });

        if (string.Equals(
            Environment.GetEnvironmentVariable("BZS_UPDATE_VISUAL_BASELINES"),
            "1",
            StringComparison.Ordinal))
        {
            Directory.CreateDirectory(baselineDirectory);
            await File.WriteAllBytesAsync(baselinePath, actual);
            return;
        }

        Assert.True(
            File.Exists(baselinePath),
            $"Missing visual baseline {baselinePath}. Run with BZS_UPDATE_VISUAL_BASELINES=1 to approve it.");
        var expected = await File.ReadAllBytesAsync(baselinePath);
        var comparison = ComparePixels(expected, actual);
        if (comparison.IsMatch)
        {
            return;
        }

        var actualDirectory = Path.Combine(repositoryRoot, "TestResults", "visual-regression");
        Directory.CreateDirectory(actualDirectory);
        var actualPath = Path.Combine(actualDirectory, fileName);
        await File.WriteAllBytesAsync(actualPath, actual);

        Assert.Fail(
            $"Visual baseline mismatch for {fileName}. "
            + $"Expected SHA256 {Convert.ToHexString(SHA256.HashData(expected))}, "
            + $"actual SHA256 {Convert.ToHexString(SHA256.HashData(actual))}. "
            + $"Different pixels: {comparison.DifferentPixels} of {comparison.TotalPixels}; "
            + $"maximum channel delta: {comparison.MaximumChannelDelta}. "
            + $"Actual screenshot: {actualPath}");
    }

    private static PixelComparison ComparePixels(byte[] expected, byte[] actual)
    {
        var expectedImage = PngScreenshot.Load(expected);
        var actualImage = PngScreenshot.Load(actual);
        if (expectedImage.Width != actualImage.Width || expectedImage.Height != actualImage.Height)
        {
            return new PixelComparison(false, int.MaxValue, 0, 0);
        }

        const int channelTolerance = 8;
        const double maximumDifferentPixelRatio = 0.005;
        var differentPixels = 0;
        var maximumChannelDelta = 0;
        var totalPixels = expectedImage.Width * expectedImage.Height;
        for (var y = 0; y < expectedImage.Height; y++)
        {
            for (var x = 0; x < expectedImage.Width; x++)
            {
                var expectedPixel = expectedImage[x, y];
                var actualPixel = actualImage[x, y];
                var delta = Math.Max(
                    Math.Max(Math.Abs(expectedPixel.R - actualPixel.R), Math.Abs(expectedPixel.G - actualPixel.G)),
                    Math.Max(Math.Abs(expectedPixel.B - actualPixel.B), Math.Abs(expectedPixel.A - actualPixel.A)));
                maximumChannelDelta = Math.Max(maximumChannelDelta, delta);
                if (delta > channelTolerance)
                {
                    differentPixels++;
                }
            }
        }

        return new PixelComparison(
            differentPixels <= totalPixels * maximumDifferentPixelRatio,
            differentPixels,
            totalPixels,
            maximumChannelDelta);
    }

    private readonly record struct PixelComparison(
        bool IsMatch,
        int DifferentPixels,
        int TotalPixels,
        int MaximumChannelDelta);

    private const float InteractiveReadinessTimeout = 60_000;

}
