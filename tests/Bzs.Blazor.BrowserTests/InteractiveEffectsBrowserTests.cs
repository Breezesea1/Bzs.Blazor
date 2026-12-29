using System.Text.Json;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class InteractiveEffectsBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task EveryFamilyExportsTheEditedCompositionAndServesLocalSource()
    {
        BeginBrowserGateTest();
        var lab = await OpenAsync("en-US", "Interactive effects");
        await Select("Text treatment", "Roll");
        await Select("Entrance motion", "Slide");
        await Select("Edge lighting", "LuminousEdge");
        await Select("Pointer response", "Trail");
        await Select("Station transition", "Shape");
        await Select("Activity state", "VoiceActivity");
        var duration = lab.GetByRole(AriaRole.Slider, new() { Name = "Duration (ms)" });
        await duration.FillAsync("680");
        var voiceLevel = lab.GetByRole(AriaRole.Slider, new() { Name = "Voice level" });
        await voiceLevel.FillAsync("35");
        await lab.GetByRole(AriaRole.Button, new() { Name = "Library", Exact = true }).PressAsync("Enter");
        await Expect(lab.GetByRole(AriaRole.Heading, new() { Name = "Library", Exact = true })).ToBeVisibleAsync();
        await Expect(lab.GetByText("The receiver detects voice activity.", new() { Exact = true })).ToBeVisibleAsync();
        await lab.GetByRole(AriaRole.Button, new() { Name = "Replay preview" }).PressAsync("Enter");

        await lab.GetByText("Interactive effect source and export", new() { Exact = true }).ClickAsync();
        var links = await lab.GetByRole(AriaRole.Link).AllAsync();
        Assert.True(links.Count >= 5);
        foreach (var link in links)
        {
            var href = await link.GetAttributeAsync("href");
            Assert.StartsWith("_content/Bzs.Blazor.Effects/", href);
            var response = await Page.APIRequest.GetAsync(new Uri(new Uri(Page.Url), "/" + href).AbsoluteUri);
            Assert.True(response.Ok, $"Local effect source {href} returned {response.Status}");
        }

        var json = lab.Locator("pre[aria-label=JSON]");
        await Expect(json).ToContainTextAsync("\"readings\": 13");
        using var accepted = JsonDocument.Parse(await json.InnerTextAsync());
        var settings = accepted.RootElement;
        Assert.Equal("library", settings.GetProperty("destination").GetString());
        Assert.Equal("Roll", settings.GetProperty("textTreatment").GetString());
        Assert.Equal("Slide", settings.GetProperty("entrance").GetString());
        Assert.Equal("LuminousEdge", settings.GetProperty("edge").GetString());
        Assert.Equal("Trail", settings.GetProperty("pointer").GetString());
        Assert.Equal("Shape", settings.GetProperty("transition").GetString());
        Assert.Equal("VoiceActivity", settings.GetProperty("activity").GetString());
        Assert.Equal(680, settings.GetProperty("durationMs").GetInt32());
        Assert.Equal(35, settings.GetProperty("voiceLevel").GetInt32());

        await Select("Preview motion", "Off");
        var razor = lab.Locator("pre[aria-label=Razor]");
        await Expect(razor).ToContainTextAsync("Motion=\"BzsMotion.Off\"");
        await Expect(razor).ToContainTextAsync("private int _readings = 13;");
        await Expect(lab.GetByText("The receiver detects voice activity.", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("interactive effect sources and exports");

        Task Select(string name, string value) =>
            lab.GetByRole(AriaRole.Combobox, new() { Name = name, Exact = true }).SelectOptionAsync(value);
    }

    [Fact]
    public async Task ChineseDescriptionsAndStatusArePresentWithReducedMotion()
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        var lab = await OpenAsync("zh-Hans", "交互特效");
        await Expect(lab.GetByText("在信号台上组合文字", new() { Exact = false })).ToBeVisibleAsync();
        await lab.GetByRole(AriaRole.Combobox, new() { Name = "当前活动" }).SelectOptionAsync("VoiceActivity");
        await Expect(lab.GetByText("接收器检测到声音。", new() { Exact = true })).ToBeVisibleAsync();
        await lab.GetByRole(AriaRole.Button, new() { Name = "检查接收器" }).PressAsync("Enter");
        await Expect(lab.GetByText("接收器离线。", new() { Exact = true })).ToBeVisibleAsync();
        await lab.GetByText("交互特效源码与导出", new() { Exact = true }).ClickAsync();
        await Expect(lab.GetByRole(AriaRole.Link, new() { Name = "场景过渡源码" })).ToBeVisibleAsync();
        await Expect(lab.Locator("pre[aria-label=Razor]")).ToContainTextAsync("切换场景");
        await Expect(lab.Locator("pre[aria-label=JSON]")).ToContainTextAsync("\"culture\": \"zh-Hans\"");
        AssertNoUnexpectedBrowserErrors("Chinese static feedback");
    }

    private async Task<ILocator> OpenAsync(string culture, string title)
    {
        await Page.GotoAsync(new Uri(new Uri(server.Urls.Root()), $"labs/effects?culture={culture}").AbsoluteUri);
        var lab = Page.GetByRole(AriaRole.Region, new() { Name = title, Exact = true });
        await Expect(lab.GetByRole(AriaRole.Combobox).First).ToBeEnabledAsync();
        return lab;
    }
}
