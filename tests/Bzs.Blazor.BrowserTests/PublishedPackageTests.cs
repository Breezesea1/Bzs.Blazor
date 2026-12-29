using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

public sealed class PublishedPackageTests : BrowserGatePageTest
{
    private const string EffectsPackage = "Bzs.Blazor.Effects";
    private const string HaloStylesheet = $"_content/{EffectsPackage}/halo";
    private const string HaloModule = $"_content/{EffectsPackage}/Components/Halo/BzsHalo";

    [PublishedPackageFact("trimmed")]
    public Task TrimmedConsumerRemainsInteractiveAfterNavigation() => ExerciseNavigationAsync("trimmed");

    [PublishedPackageFact("aot")]
    public Task AotConsumerRemainsInteractiveAfterNavigation() => ExerciseNavigationAsync("aot");

    private async Task ExerciseNavigationAsync(string runtime)
    {
        var combination = Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION");
        BeginBrowserGateTest($"{runtime}-{combination}");
        var baseUri = new Uri(Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_BASE_URL")!);
        var runtimeUri = new Uri(baseUri, $"{runtime}/");
        var formUri = new Uri(runtimeUri, "index.html");
        var destinationUri = new Uri(runtimeUri, "package-details");
        var withEffects = combination == "combined";
        var requests = new ConcurrentQueue<(Uri Url, string ResourceType)>();
        var successfulResponses = new ConcurrentQueue<Uri>();
        Page.Request += (_, request) => requests.Enqueue((new Uri(request.Url), request.ResourceType));
        Page.Response += (_, response) =>
        {
            if (response.Ok)
            {
                successfulResponses.Enqueue(new Uri(response.Url));
            }
        };

        var response = await Page.GotoAsync(formUri.AbsoluteUri);
        Assert.True(response?.Ok == true, $"Could not load {formUri}.");
        await Expect(Page.GetByText("Interactive package ready", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByTestId("package-build")).ToHaveTextAsync(runtime);
        var native = Assert.Single(successfulResponses.Distinct(), uri =>
            MatchesAsset(uri, runtimeUri, "_framework/dotnet.native", ".wasm"));
        await AssertNativeCompilationAsync(native, runtime, withEffects);
        await Expect(Page.GetByTestId("aot-culture")).ToHaveTextAsync("zh-Hans");
        var search = Page.GetByRole(AriaRole.Searchbox, new() { Name = "Package search", Exact = true });
        await search.FillAsync("Before navigation");
        await Expect(Page.GetByTestId("aot-search-value")).ToHaveTextAsync("Before navigation");
        Assert.DoesNotContain(requests, request =>
            MatchesAsset(request.Url, runtimeUri, HaloStylesheet, ".css")
            || MatchesAsset(request.Url, runtimeUri, HaloModule, ".razor.js"));

        var details = Page.GetByRole(AriaRole.Link, new() { Name = "Package details", Exact = true });
        var halo = Page.GetByRole(AriaRole.Region, new() { Name = "Package halo", Exact = true });
        await details.ClickAsync();
        await Expect(Page).ToHaveURLAsync(destinationUri.AbsoluteUri);
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "Package details", Exact = true }))
            .ToBeVisibleAsync();
        await Expect(search).ToHaveCountAsync(0);
        if (withEffects)
        {
            await Expect(halo).ToBeVisibleAsync();
        }

        await Page.GetByRole(AriaRole.Link, new() { Name = "Package form", Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(formUri.AbsoluteUri);
        await Expect(Page.GetByText("Interactive package ready", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(halo).ToHaveCountAsync(0);
        await Expect(search).ToHaveValueAsync(string.Empty);
        await search.FillAsync("After navigation");
        await Expect(Page.GetByTestId("aot-search-value")).ToHaveTextAsync("After navigation");

        var password = Page.GetByTestId("aot-password");
        await password.FillAsync("LocalPackage42!");
        var showPassword = Page.GetByRole(AriaRole.Button, new() { Name = "Show package password", Exact = true });
        var hidePassword = Page.GetByRole(AriaRole.Button, new() { Name = "Hide package password", Exact = true });
        var concealedIcon = showPassword.Locator("svg");
        var revealedIcon = hidePassword.Locator("svg");

        await Expect(concealedIcon).ToBeVisibleAsync();
        var concealedShape = concealedIcon.Locator("path");
        var visiblePath = new Regex(@"\S");
        await Expect(concealedShape).ToHaveAttributeAsync("d", visiblePath);
        var originalPath = await concealedShape.GetAttributeAsync("d");
        Assert.NotNull(originalPath);

        await showPassword.ClickAsync();
        await Expect(password).ToHaveAttributeAsync("type", "text");
        await Expect(revealedIcon).ToBeVisibleAsync();
        var revealedShape = revealedIcon.Locator("path");
        await Expect(revealedShape).ToHaveAttributeAsync("d", visiblePath);
        await Expect(revealedShape).Not.ToHaveAttributeAsync("d", originalPath);

        await hidePassword.ClickAsync();
        await Expect(password).ToHaveAttributeAsync("type", "password");
        await Expect(concealedIcon).ToBeVisibleAsync();
        await Expect(concealedShape).ToHaveAttributeAsync("d", originalPath);

        if (withEffects)
        {
            await details.ClickAsync();
            await Expect(Page).ToHaveURLAsync(destinationUri.AbsoluteUri);
            await AssertHaloFollowsPointerAsync(halo);
            AssertAssetLoaded(successfulResponses, runtimeUri, HaloStylesheet, ".css");
            AssertAssetLoaded(successfulResponses, runtimeUri, HaloModule, ".razor.js");
        }
        else
        {
            Assert.DoesNotContain(requests, request => request.Url.AbsolutePath
                .Contains(EffectsPackage, StringComparison.OrdinalIgnoreCase));
        }

        var document = Assert.Single(requests, request => request.ResourceType == "document");
        Assert.Equal(formUri, document.Url);
        Assert.All(requests, request => Assert.True(runtimeUri.IsBaseOf(request.Url), request.Url.AbsoluteUri));
        AssertAssetLoaded(successfulResponses, runtimeUri, "_content/Bzs.Blazor/bzs.blazor", ".css");
        AssertAssetLoaded(successfulResponses, runtimeUri, "_content/Bzs.Blazor/Components/Form/BzsPasswordInput", ".razor.js");
        AssertAssetLoaded(successfulResponses, runtimeUri, "_framework/zh-Hans/Bzs.Blazor.resources", ".wasm");
        AssertAssetLoaded(successfulResponses, runtimeUri, "_framework/icudt", ".dat");

        AssertNoUnexpectedBrowserErrors(runtime);
    }

    private async Task AssertNativeCompilationAsync(Uri native, string runtime, bool withEffects)
    {
        // Verify the Wasm actually loaded by this browser, independently of the
        // application's build marker and the output folder selected by the host.
        var methods = await Page.EvaluateAsync<string[]>(
            """
            async url => {
                const response = await fetch(url);
                if (!response.ok) throw new Error("Failed to reload the native Wasm module");
                const module = await WebAssembly.compile(await response.arrayBuffer());
                return WebAssembly.Module.exports(module)
                    .filter(entry => entry.kind === "function" && entry.name.startsWith("mono_aot_Bzs_Blazor"))
                    .map(entry => entry.name);
            }
            """, native.AbsoluteUri);
        var aot = runtime == "aot";
        Assert.Equal(aot, methods.Contains("mono_aot_Bzs_Blazor_Consumer_Aot_get_method"));
        Assert.Equal(aot, methods.Contains("mono_aot_Bzs_Blazor_get_method"));
        Assert.Equal(aot && withEffects, methods.Contains("mono_aot_Bzs_Blazor_Effects_get_method"));
    }

    private async Task AssertHaloFollowsPointerAsync(ILocator halo)
    {
        await Expect(halo.And(Page.Locator(":defined"))).ToBeVisibleAsync();
        await Expect(halo).ToHaveCSSAsync("display", "block");
        var bounds = await halo.BoundingBoxAsync();
        Assert.NotNull(bounds);

        const string readGlow = "halo => getComputedStyle(halo, '::after').backgroundImage";
        await halo.HoverAsync(new() { Position = new() { X = 6, Y = 6 } });
        var leftGlow = await halo.EvaluateAsync<string>(readGlow);
        await halo.HoverAsync(new() { Position = new() { X = bounds.Width - 6, Y = 6 } });
        var rightGlow = await halo.EvaluateAsync<string>(readGlow);
        Assert.StartsWith("radial-gradient(", leftGlow, StringComparison.Ordinal);
        Assert.StartsWith("radial-gradient(", rightGlow, StringComparison.Ordinal);
        Assert.NotEqual(leftGlow, rightGlow);
    }

    private static void AssertAssetLoaded(
        IEnumerable<Uri> responses, Uri runtimeUri, string assetStem, string extension) =>
        Assert.True(responses.Any(uri => MatchesAsset(uri, runtimeUri, assetStem, extension)),
            $"No successful response matched {new Uri(runtimeUri, assetStem + extension)}.");

    private static bool MatchesAsset(Uri uri, Uri runtimeUri, string assetStem, string extension)
    {
        var stem = new Uri(runtimeUri, assetStem).AbsolutePath;
        var pattern = $"^{Regex.Escape(stem)}(?:\\.[a-z0-9]{{10}})?{Regex.Escape(extension)}$";
        return Regex.IsMatch(uri.AbsolutePath, pattern);
    }

    private sealed class PublishedPackageFactAttribute : FactAttribute
    {
        public PublishedPackageFactAttribute(string runtime)
        {
            var runtimes = Environment.GetEnvironmentVariable("BZS_PACKAGE_CONSUMER_RUNTIMES")?
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var combination = Environment.GetEnvironmentVariable("BZS_EFFECTS_PACKAGE_COMBINATION");
            if (runtimes?.Contains(runtime, StringComparer.Ordinal) != true || combination is not ("core" or "combined"))
            {
                Skip = "Run against the matching published runtime and package combination in scripts/verify-release.ps1.";
            }
        }
    }
}
