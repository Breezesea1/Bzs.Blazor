using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public abstract partial class CatalogInventoryJourney
{
    private const int ReferenceBatchCount = 4;

    [Theory]
    [InlineData(DemoDestinationUrls.Chinese, 0)]
    [InlineData(DemoDestinationUrls.Chinese, 1)]
    [InlineData(DemoDestinationUrls.Chinese, 2)]
    [InlineData(DemoDestinationUrls.Chinese, 3)]
    [InlineData(DemoDestinationUrls.English, 0)]
    [InlineData(DemoDestinationUrls.English, 1)]
    [InlineData(DemoDestinationUrls.English, 2)]
    [InlineData(DemoDestinationUrls.English, 3)]
    public async Task EveryComponentReferenceWorksByDirectLinkAndIndexNavigation(string culture, int batch)
    {
        BeginBrowserGateTest($"{culture}-{batch}");
        SetCulture(culture);
        Page.SetDefaultTimeout(CheckTimeout);
        Page.SetDefaultNavigationTimeout(StartupTimeout);
        var failures = new List<string>();
        var references = DemoCatalogDestinations.ComponentReferences.OrderBy(destination => destination.Id, StringComparer.Ordinal)
            .Where((_, index) => index % ReferenceBatchCount == batch).ToArray();
        Assert.NotEmpty(references);

        var downloads = new FrameworkDownloads(Page, Urls.Root(culture));
        await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        await WarmCatalogAsync(culture);
        var indexUrl = Urls.To(DemoCatalogDestinations.Components, culture);
        var indexHeading = DemoText.Chrome.AllComponents;

        foreach (var destination in references)
        {
            var title = DemoCatalogChrome.GetName(destination);
            await CheckAsync(failures, $"direct {destination.Id}", async () =>
            {
                await OpenAsync(destination, title, culture);
                await Expect(CopyButton).ToBeEnabledAsync(new() { Timeout = StartupTimeout });
                await AssertReferenceDocumentationAsync(destination, culture);
            });
            await CheckAsync(failures, $"axe {destination.Id}", () => AuditAsync(Urls.To(destination, culture)));
            await downloads.FinishAsync();
        }

        await OpenAsync(DemoCatalogDestinations.Components, indexHeading, culture);
        await downloads.FinishAsync();

        foreach (var destination in references)
        {
            var title = DemoCatalogChrome.GetName(destination);
            var url = Urls.To(destination, culture);
            var component = ComponentName(destination);
            await CheckAsync(failures, $"navigation {destination.Id}", () =>
                FollowAsync(Named(Main, AriaRole.Link, $"{title} {component}"), url, title, culture));

            if (Page.Url == url)
            {
                await CheckAsync(failures, $"interactive example {destination.Id}", () => ExerciseReferenceAsync(destination));
            }

            await downloads.FinishAsync();
            await CheckAsync(failures, $"return from {destination.Id}", async () =>
            {
                // Icon is a dedicated reference whose header returns to Foundation.
                var origin = destination == DemoCatalogDestinations.Icon ? Navigation : Main;
                await FollowAsync(Named(origin, AriaRole.Link, indexHeading), indexUrl, indexHeading, culture);
            });

            // Keep later routes independently checkable after an earlier route fails.
            if (Page.Url != indexUrl)
                await OpenAsync(DemoCatalogDestinations.Components, indexHeading, culture);
            await downloads.FinishAsync();
        }

        failures.AddRange(downloads.Failures);
        FinishInventory(failures);
    }

    private ILocator CopyButton => Named(Main, AriaRole.Button, DemoText.ComponentReference.CopyRazor);

    private async Task AssertReferenceDocumentationAsync(DemoCatalogDestination destination, string culture)
    {
        var name = ComponentName(destination);
        var article = Named(Main, AriaRole.Article, DemoCatalogChrome.GetName(destination));
        await Expect(article.Locator("header code")).ToHaveTextAsync(name);
        ReferenceDirectory.TryGet(destination, out var entry);

        var parameters = Named(Main, AriaRole.Region, DemoText.ComponentReference.Parameters);
        await Expect(parameters).ToBeVisibleAsync();
        if (entry is null)
        {
            await Expect(parameters.GetByRole(AriaRole.Rowheader, new() { Name = nameof(BzsIcon.AccessibleName) }))
                .ToBeVisibleAsync();
            var size = parameters.GetByRole(AriaRole.Row).Filter(new()
            {
                Has = Page.GetByRole(AriaRole.Rowheader, new() { Name = nameof(BzsIcon.Size), Exact = true }),
            });
            await Expect(Named(size, AriaRole.Cell, "BzsSize?")).ToBeVisibleAsync();
            await Expect(size).ToContainTextAsync(Localized("继承当前字号", "inherits the surrounding font size"));
        }
        else
        {
            await Expect(parameters.Locator("p")).ToHaveTextAsync(entry.Parameters);
            Assert.Equal(entry.Api.Where(item => !item.IsEvent && !item.IsTemplate).Select(item => item.Name),
                await parameters.Locator("dt code").AllTextContentsAsync());
            await AssertApiAsync(DemoText.ComponentReference.Events, entry.Api.Where(item => item.IsEvent));
            await AssertApiAsync(DemoText.ComponentReference.Templates, entry.Api.Where(item => item.IsTemplate));
            var keyboard = Named(Main, AriaRole.Region, DemoText.ComponentReference.Accessibility);
            await Expect(keyboard.Locator("p")).ToHaveTextAsync(entry.Keyboard);
        }

        var usage = Named(Main, AriaRole.Region, DemoText.ComponentReference.Usage);
        await Expect(usage).ToBeVisibleAsync();
        var guidance = Main.GetByRole(AriaRole.Heading,
            new() { Name = DemoText.ComponentReference.Accessibility, Exact = true });
        await Expect(guidance).ToBeVisibleAsync();

        var parent = entry is null ? DemoCatalogDestinations.Foundation : DemoCatalogDestinations.Components;
        await AssertLinkAsync(Main, parent, culture);
        if (entry is not null)
        {
            await Expect(usage.Locator("p")).ToHaveTextAsync(entry.Usage);
            await AssertLinkAsync(usage, entry.Group, culture);
        }

        var related = Named(Main, AriaRole.Region, DemoText.ComponentReference.Related);
        await Expect(related.GetByRole(AriaRole.Link)).ToHaveCountAsync(2);
        var first = entry is null ? DemoCatalogDestinations.Feedback
            : ReferenceDirectory.Find(entry.RelatedSlug)?.Destination ?? DemoCatalogDestinations.Icon;
        var second = entry is null ? DemoCatalogDestinations.ThemeFoundation : DemoCatalogDestinations.DesignSystem;
        Assert.NotSame(destination, first);
        Assert.NotSame(first, second);
        await AssertLinkAsync(related, first, culture);
        await AssertLinkAsync(related, second, culture);

        const string sourceRoot = "https://github.com/Breezesea1/Bzs.Blazor/tree/main/";
        var source = Named(Main, AriaRole.Link, DemoText.ComponentReference.ViewSource);
        await Expect(source).ToBeVisibleAsync();
        var href = await source.GetAttributeAsync("href");
        Assert.StartsWith(sourceRoot + "src/", href, StringComparison.Ordinal);
        var sourceFolder = Path.Combine(RepositoryLayout.Root, href![sourceRoot.Length..]);
        Assert.True(Directory.Exists(sourceFolder), $"Source link points to an absent directory: {href}");
        Assert.True(Directory.EnumerateFiles(sourceFolder, $"{name}.razor", SearchOption.AllDirectories).Any(),
            $"Source link does not contain {name}.razor: {href}");
    }

    private async Task AssertApiAsync(string title, IEnumerable<ReferenceParameter> members)
    {
        var section = Named(Main, AriaRole.Region, title);
        await Expect(section).ToBeVisibleAsync();
        await Expect(section.Locator("p")).ToHaveTextAsync(new Regex("\\S"));
        Assert.Equal(members.Select(member => member.Name), await section.Locator("dt code").AllTextContentsAsync());
    }

    private async Task AssertLinkAsync(ILocator origin, DemoCatalogDestination destination, string culture)
    {
        var link = Named(origin, AriaRole.Link, DemoCatalogChrome.GetName(destination));
        await Expect(link).ToBeVisibleAsync(new() { Timeout = CheckTimeout });
        Assert.Equal(Urls.To(destination, culture), await link.EvaluateAsync<string>("anchor => anchor.href"));
    }

    private async Task ExerciseReferenceAsync(DemoCatalogDestination destination)
    {
        await Expect(CopyButton).ToBeEnabledAsync(new() { Timeout = CheckTimeout });
        var code = Main.Locator("pre code");
        if (destination == DemoCatalogDestinations.Icon)
        {
            await ExerciseIconAsync(code);
        }
        else
        {
            var entry = ReferenceDirectory.Find(destination.Id["component-".Length..])!;
            var settings = Named(Main, AriaRole.Group, Localized("示例设置", "Example settings"));
            var alternate = Named(settings, AriaRole.Button, entry.Setting);
            var preview = Named(Main, AriaRole.Group, Localized("组件预览", "Component preview"));

            await Expect(preview).ToBeVisibleAsync();
            await Expect(alternate).ToBeEnabledAsync();
            await Expect(alternate).ToHaveAttributeAsync("aria-pressed", "false");
            // Confirmation is opened through IBzsDialogService and appears in the snippet as BzsConfirmationOptions.
            var exampleComponent = entry.ComponentName == nameof(BzsConfirmation)
                ? nameof(BzsConfirmationOptions)
                : "<" + entry.ComponentName;
            await Expect(code).ToContainTextAsync(exampleComponent);
            await Expect(code).ToContainTextAsync("Alternate = false");
            if (entry.Slug == "optical-background")
                await ExpectOpticalBackgroundAsync(preview, opaque: true);
            var before = await ReadPreviewAsync(preview);
            await alternate.PressAsync("Space");
            await Expect(alternate).ToHaveAttributeAsync("aria-pressed", "true");
            await Expect(code).ToContainTextAsync("Alternate = true");
            if (!await AssertPreviewBehaviorAsync(entry.Slug, preview))
            {
                var after = await ReadPreviewAsync(preview);
                Assert.True(before != after, $"Alternate setting '{entry.Setting}' did not change the component preview.");
            }

            await Named(settings, AriaRole.Button, Localized("深色预览", "Dark preview")).PressAsync("Enter");
            await Expect(preview).ToHaveCSSAsync("color-scheme", "dark");
            await Named(settings, AriaRole.Button, Localized("纯色背景", "Solid background")).PressAsync("Enter");
            await Expect(code).ToContainTextAsync("BzsThemeMode.Dark");
            await Expect(code).ToContainTextAsync("BzsMaterial.Solid");
        }

        await CopyButton.ClickAsync(new() { Timeout = CheckTimeout });
        var status = Main.GetByRole(AriaRole.Status).Filter(new() { HasTextString = DemoText.ComponentReference.Copied });
        await Expect(status).ToHaveTextAsync(DemoText.ComponentReference.Copied, new() { Timeout = CheckTimeout });
        var copied = await Page.EvaluateAsync<string>("navigator.clipboard.readText()");
        Assert.Equal((await code.TextContentAsync())!.ReplaceLineEndings(), copied.ReplaceLineEndings());
    }

    private async Task ExerciseIconAsync(ILocator code)
    {
        var preview = Named(Main, AriaRole.Group, DemoText.Icon.Preview);
        await Expect(Named(preview, AriaRole.Img, DemoText.Icon.InitialName)).ToBeVisibleAsync();
        await Expect(code).ToContainTextAsync("BzsIcons.Info");
        var glyph = Named(Main, AriaRole.Combobox, DemoText.Icon.Glyph);
        await glyph.PressAsync("Enter");
        var calendar = DemoText.Icon.GlyphLabel(nameof(BzsIcons.Calendar));
        await Named(Main, AriaRole.Option, calendar).ClickAsync();
        var icon = Named(preview, AriaRole.Img, calendar);
        await Expect(icon).ToBeVisibleAsync();
        await Named(Main, AriaRole.Radiogroup, DemoText.Icon.Size)
            .GetByText("24 px", new() { Exact = true }).ClickAsync();
        await Expect(icon).ToHaveCSSAsync("width", "24px");
        await Expect(icon).ToHaveCSSAsync("height", "24px");
        await Expect(code).ToHaveTextAsync(
            $"<BzsIcon Icon=\"BzsIcons.Calendar\" AccessibleName=\"{calendar}\" Size=\"BzsSize.Large\" />");
    }

    private static string ComponentName(DemoCatalogDestination destination) =>
        ReferenceDirectory.TryGet(destination, out var entry) ? entry.ComponentName : nameof(BzsIcon);

    private static ILocator Named(ILocator scope, AriaRole role, string name) =>
        scope.GetByRole(role, new() { Name = name, Exact = true });

    // Blazor can finish the first interactive server render while the Auto runtime is still
    // fetching WASM. Warm the application once, then let outstanding framework requests drain.
    private sealed class FrameworkDownloads
    {
        private readonly ConcurrentDictionary<IRequest, TaskCompletionSource> _pending = new();
        private readonly ConcurrentQueue<string> _failures = new();

        internal FrameworkDownloads(IPage page, string baseUrl)
        {
            var framework = new Uri(new Uri(baseUrl), "_framework/").AbsoluteUri;
            page.Request += (_, request) =>
            {
                if (request.Url.StartsWith(framework, StringComparison.Ordinal))
                    _pending.TryAdd(request, new(TaskCreationOptions.RunContinuationsAsynchronously));
            };
            page.RequestFinished += (_, request) => Complete(request);
            page.RequestFailed += (_, request) =>
            {
                if (Complete(request))
                    _failures.Enqueue($"Framework request failed: {request.Url} ({request.Failure})");
            };
        }

        internal IEnumerable<string> Failures => _failures;

        internal async Task FinishAsync()
        {
            while (!_pending.IsEmpty)
                await Task.WhenAll(_pending.Values.Select(item => item.Task)).WaitAsync(TimeSpan.FromSeconds(45));
        }

        private bool Complete(IRequest request) =>
            _pending.TryRemove(request, out var completion) && completion.TrySetResult();
    }
}
