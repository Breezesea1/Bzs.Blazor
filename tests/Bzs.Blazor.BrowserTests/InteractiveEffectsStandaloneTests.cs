using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class InteractiveEffectsStandaloneTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task InteractiveExportsAndSourceLinksWorkUnderThePublishedBasePath()
    {
        BeginBrowserGateTest();
        await Page.EmulateMediaAsync(new() { ReducedMotion = ReducedMotion.Reduce });
        await Page.GotoAsync(new Uri(new Uri(server.Urls.Root()), "labs/effects").AbsoluteUri);
        var lab = Page.GetByRole(AriaRole.Region, new() { Name = "交互特效", Exact = true });
        var motion = lab.GetByRole(AriaRole.Combobox, new() { Name = "动画", Exact = true });
        await Expect(motion).ToBeEnabledAsync();
        await motion.SelectOptionAsync("Off");
        await lab.GetByRole(AriaRole.Button, new() { Name = "发送信号", Exact = true }).PressAsync("Enter");
        await Expect(lab.GetByText("信号已发送。", new() { Exact = true })).ToBeVisibleAsync();

        await lab.GetByText("交互特效源码与导出", new() { Exact = true }).ClickAsync();
        await Expect(lab.Locator("pre[aria-label=Razor]")).ToContainTextAsync("BzsMotion.Off");

        var links = await lab.GetByRole(AriaRole.Link).AllAsync();
        Assert.True(links.Count >= 5);
        foreach (var link in links)
        {
            var href = await link.EvaluateAsync<string>("element => element.href");
            Assert.StartsWith(new Uri(new Uri(server.Urls.Root()), "_content/Bzs.Blazor.Effects/").AbsoluteUri, href);
            var response = await Page.APIRequest.GetAsync(href);
            Assert.True(response.Ok, $"Published source {href} returned {response.Status}.");
        }

        AssertNoUnexpectedBrowserErrors("interactive effects under the standalone base path");
    }
}
