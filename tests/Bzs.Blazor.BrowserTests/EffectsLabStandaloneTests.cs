using System.IO.Compression;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class EffectsLabStandaloneTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData("Gallery/BzsGallery")]
    [InlineData("Navigation/BzsEffectDock")]
    [InlineData("Navigation/BzsFluidMenu")]
    [InlineData("Navigation/BzsPillNavigation")]
    [InlineData("Transitions/BzsPageTransition")]
    public async Task PrecompressedStylesMatchThePublishedStylesheet(string component)
    {
        using var client = new HttpClient { BaseAddress = new Uri(server.Urls.Root()) };
        var path = $"_content/Bzs.Blazor.Effects/Components/{component}.razor.css";
        var stylesheet = await client.GetByteArrayAsync(path);

        foreach (var extension in new[] { ".gz", ".br" })
        {
            await using var encoded = await client.GetStreamAsync(path + extension);
            await using Stream decoded = extension == ".gz"
                ? new GZipStream(encoded, CompressionMode.Decompress)
                : new BrotliStream(encoded, CompressionMode.Decompress);
            using var content = new MemoryStream();
            await decoded.CopyToAsync(content);
            Assert.Equal(stylesheet, content.ToArray());
        }
    }

    [Fact]
    public async Task TheStandaloneHostKeepsItsBasePathAndChineseCopyThroughClientNavigation()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(390, 844);
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var url = new Uri(new Uri(server.Urls.Root()), "labs/effects");
        await Page.GotoAsync(url.AbsoluteUri);

        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "特效实验室", Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByText("静态背景", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(Page.GetByRole(AriaRole.Region, new() { Name = "渲染测量" }).GetByRole(AriaRole.Status))
            .ToContainTextAsync("已暂停");
        Assert.True(await Page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
        var axe = await Page.RunCatalogAxeAsync();
        Assert.DoesNotContain(axe.Violations, violation => violation.Impact is "critical" or "serious");
        await Page.EvaluateAsync("window.effectsLabVisit = true");

        var destinations = Page.GetByRole(AriaRole.Navigation, new() { Name = "过渡场景" });
        await destinations.GetByRole(AriaRole.Link, new() { Name = "资料库", Exact = true }).PressAsync("Enter");
        await Expect(Page).ToHaveURLAsync(new Regex(@"/Bzs\.Blazor/labs/effects\?.*transitionDestination=library"));
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "资料库信号" })).ToBeFocusedAsync();
        Assert.True(await Page.EvaluateAsync<bool>("window.effectsLabVisit"));

        await Page.GoBackAsync();
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Name = "工作室信号" })).ToBeFocusedAsync();
        AssertNoUnexpectedBrowserErrors("standalone effects lab");
    }
}
