using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ReferenceJourneyTests(DemoServerFixture server) : ReferenceJourneys
{
    [Fact]
    public Task ServerSearchAndCopy() => SearchAndCopyAsync(server.Urls);

    [Fact]
    public async Task AllReferencesRemainLinkedWhileSearchAwaitsActivation()
    {
        BeginBrowserGateTest();
        var paused = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await Page.RouteAsync("**/_blazor/negotiate*", async route =>
        {
            paused.TrySetResult();
            await resume.Task;
            await route.ContinueAsync();
        }, new() { Times = 1 });
        var main = Page.GetByRole(AriaRole.Main);
        var search = main.GetByRole(AriaRole.Textbox, new() { Name = "Search components" });
        var groups = main.GetByRole(AriaRole.Combobox, new() { Name = "Component group" });
        var links = main.GetByRole(AriaRole.Link);
        try
        {
            await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Components, DemoDestinationUrls.English));
            await paused.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Expect(links).ToHaveCountAsync(DemoCatalogDestinations.ComponentReferences.Count());
            Assert.True(await search.IsDisabledAsync(), "A query typed before activation would be lost.");
            Assert.True(await groups.IsDisabledAsync(), "An early group selection would be lost.");
        }
        finally
        {
            resume.TrySetResult();
        }

        await Expect(search).ToBeEnabledAsync();
        await Expect(groups).ToBeEnabledAsync();
        await search.FillAsync("BzsButton");
        await Expect(links.Filter(new() { HasTextString = "BzsIcon" })).ToHaveCountAsync(0);
        await Expect(links.Filter(new() { HasTextString = "BzsButton" }).First).ToBeVisibleAsync();
        await search.ClearAsync();
        await Expect(links).ToHaveCountAsync(DemoCatalogDestinations.ComponentReferences.Count());
        await groups.SelectOptionAsync(new SelectOptionValue { Index = 1 });
        await Expect(links).Not.ToHaveCountAsync(DemoCatalogDestinations.ComponentReferences.Count());
        await Expect(links.First).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("Component index activation");
    }

    [Fact]
    public async Task UnknownComponentReturnsNotFound()
    {
        var response = await Page.GotoAsync(new Uri(new Uri(server.Urls.Root()), "components/unknown-example").AbsoluteUri);
        Assert.Equal(404, response?.Status);
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class PublishedReferenceJourneyTests(StandaloneWebAssemblyFixture server) : ReferenceJourneys
{
    [Fact]
    public Task StandaloneSearchAndCopy() => SearchAndCopyAsync(server.Urls);
}

public abstract class ReferenceJourneys : BrowserGatePageTest
{
    protected async Task SearchAndCopyAsync(DemoDestinationUrls urls)
    {
        BeginBrowserGateTest();
        if (BrowserName == "chromium")
            await Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        var button = ReferenceDirectory.Find("button")!.Destination;
        var response = await Page.GotoAsync(urls.To(button));
        Assert.True(response?.Ok);
        var heading = Page.GetByRole(AriaRole.Heading, new() { Level = 1 });
        await Expect(heading).ToHaveTextAsync("按钮");
        var language = Page.GetByRole(AriaRole.Radiogroup, new() { Name = "目录语言" });
        await Expect(Page.GetByRole(AriaRole.Button, new() { Name = "复制 Razor" })).ToBeEnabledAsync();
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await language.GetByText("English", new() { Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(button, DemoDestinationUrls.English));
        await Expect(heading).ToHaveTextAsync("Button");
        var main = Page.GetByRole(AriaRole.Main);
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        await main.GetByRole(AriaRole.Link, new() { Name = "All components" }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(urls.To(DemoCatalogDestinations.Components, DemoDestinationUrls.English));
        var search = main.GetByRole(AriaRole.Textbox, new() { Name = "Search components" });
        await Expect(main.GetByRole(AriaRole.Link)).ToHaveCountAsync(DemoCatalogDestinations.ComponentReferences.Count());
        await search.FillAsync("bzsbutton");
        var link = main.GetByRole(AriaRole.Link, new() { Name = "Button BzsButton", Exact = true });
        await Expect(link).ToBeVisibleAsync();
        await Expect(main.GetByRole(AriaRole.Link, new() { Name = "Icon BzsIcon" })).ToHaveCountAsync(0);
        await link.PressAsync("Enter");
        await Expect(Page).ToHaveURLAsync(urls.To(button, DemoDestinationUrls.English));
        var example = main.GetByRole(AriaRole.Region, new() { Name = "Interactive example" });
        var save = example.GetByRole(AriaRole.Button, new() { Name = "Save draft" });
        var change = example.GetByRole(AriaRole.Button, new() { Name = "Use a destructive outline" });
        await Expect(change).ToBeEnabledAsync();
        await save.PressAsync("Enter");
        await Expect(example.GetByText("Actions · 1")).ToBeVisibleAsync();
        await change.PressAsync("Space");
        await example.GetByRole(AriaRole.Button, new() { Name = "Dark preview" }).ClickAsync();
        await example.GetByRole(AriaRole.Button, new() { Name = "Solid background" }).ClickAsync();
        await example.GetByRole(AriaRole.Button, new() { Name = "Remove draft" }).PressAsync("Space");
        await Expect(example.GetByText("Actions · 2")).ToBeVisibleAsync();
        var code = example.Locator("pre code");
        foreach (var term in new[] { "BzsThemeMode.Dark", "BzsMaterial.Solid", "Alternate = true", "BzsColor.Error" })
            await Expect(code).ToContainTextAsync(term);
        if (BrowserName == "chromium")
        {
            await example.GetByRole(AriaRole.Button, new() { Name = "Copy Razor" }).ClickAsync();
            await Expect(example.GetByText("Razor copied.")).ToBeVisibleAsync();
            var copied = await Page.EvaluateAsync<string>("navigator.clipboard.readText()");
            Assert.Equal((await code.TextContentAsync())!.ReplaceLineEndings(), copied.ReplaceLineEndings());
        }
        await Expect(main.GetByRole(AriaRole.Region, new() { Name = "Events" })).ToContainTextAsync("Click");
        await Expect(main.GetByRole(AriaRole.Region, new() { Name = "Templates" })).ToContainTextAsync("ChildContent");
        await Expect(main.GetByRole(AriaRole.Region, new() { Name = "Keyboard and accessibility" })).ToContainTextAsync("Enter");
        await Expect(main.GetByRole(AriaRole.Link, new() { Name = "View source" })).ToHaveAttributeAsync(
            "href", "https://github.com/Breezesea1/Bzs.Blazor/tree/main/src/Bzs.Blazor/Components/Button");
        var audit = await Page.RunCatalogAxeAsync();
        Assert.DoesNotContain(audit.Violations, v => v.Impact is "critical" or "serious");
        AssertNoUnexpectedBrowserErrors("component reference");
    }
}
