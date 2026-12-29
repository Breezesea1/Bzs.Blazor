using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed partial class ReferenceEffectsTests(DemoServerFixture server) : ReferenceEffectsJourneys
{
    [Fact]
    public Task GalleryKeepsSelectionInTheCarouselFallback() => GalleryFallbackAsync(server.Urls);
}

public abstract class ReferenceEffectsJourneys : BrowserGatePageTest
{
    protected async Task GalleryFallbackAsync(DemoDestinationUrls urls)
    {
        BeginBrowserGateTest();
        var preview = await OpenAsync(urls, "gallery", "Gallery");
        var gallery = preview.GetByRole(AriaRole.Region, new() { Name = "Landscape collection" });
        await Expect(gallery.GetByRole(AriaRole.Group, new() { Name = "Alpine lake" })).ToBeVisibleAsync();
        var next = gallery.GetByRole(AriaRole.Button, new() { Name = "Next item" });
        await next.PressAsync("Enter");
        await Expect(gallery.GetByRole(AriaRole.Group, new() { Name = "Coastal cliffs" })).ToBeVisibleAsync();
        await SetAlternateAsync("Use the flat carousel");
        await Expect(gallery.GetByRole(AriaRole.Group, new() { Name = "Coastal cliffs" })).ToBeVisibleAsync();
        await Expect(preview.GetByText("Flat carousel")).ToBeVisibleAsync();
        await next.PressAsync("Space");
        await Expect(gallery.GetByRole(AriaRole.Group, new() { Name = "Desert dunes" })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("gallery reference");
    }

    protected async Task<ILocator> OpenAsync(DemoDestinationUrls urls, string slug, string title)
    {
        var destination = new DemoCatalogDestination("component-" + slug, "components/" + slug, DemoCatalogDestinations.EffectsLab.Icon);
        var response = await Page.GotoAsync(urls.To(destination, DemoDestinationUrls.English));
        Assert.True(response?.Ok, $"Component reference {slug} returned HTTP {response?.Status}.");
        await Expect(Page.GetByRole(AriaRole.Heading, new() { Level = 1 })).ToHaveTextAsync(title);
        var settings = Page.GetByRole(AriaRole.Group, new() { Name = "Example settings" });
        await Expect(settings.GetByRole(AriaRole.Button, new() { Name = "Dark preview" })).ToBeEnabledAsync();
        return Page.GetByRole(AriaRole.Group, new() { Name = "Component preview", Exact = true });
    }

    protected async Task SetAlternateAsync(string label)
    {
        var setting = Page.GetByRole(AriaRole.Group, new() { Name = "Example settings" })
            .GetByRole(AriaRole.Button, new() { Name = label, Exact = true });
        await Expect(setting).ToBeEnabledAsync();
        await setting.PressAsync("Space");
        var example = Page.GetByRole(AriaRole.Region, new() { Name = "Interactive example" });
        await Expect(example.Locator("pre code")).ToContainTextAsync("Alternate = true");
    }
}
