using Bunit;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Tests;

public sealed class EffectsGalleryTests
{
    [Fact]
    public void GalleryKeepsTheAcceptedItemThroughNavigationRequestsAndReorderingWithoutGraphics()
    {
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var north = new BzsCarouselItem("n", "North ridge");
        var east = new BzsCarouselItem("e", "Eastern bay");
        var requests = new List<string>();
        var gallery = context.Render<BzsGallery>(parameters => parameters
            .Add(component => component.Items, new[] { north, east })
            .Add(component => component.CurrentId, east.Id)
            .Add(component => component.CurrentIdChanged, (string id) => requests.Add(id))
            .Add(component => component.AccessibleName, "Coast")
            .Add(component => component.ItemContent, item => $"View {item.Label}"));

        gallery.Find("button[aria-label='Next item']").Click();
        Assert.Equal(["n"], requests);
        Assert.Contains("View Eastern bay", gallery.Markup);
        gallery.Render(parameters => parameters.Add(component => component.Items, new[] { east, north }));
        Assert.Contains("Eastern bay", gallery.Find("[aria-label='Coast'] [role='status']").TextContent);
        gallery.Render(parameters => parameters.Add(component => component.Items, new[] { north }));
        Assert.Contains("View North ridge", gallery.Markup);
        Assert.Equal("true", gallery.Find("button[aria-label='Next item']").GetAttribute("aria-disabled"));
        gallery.Render(parameters => parameters.Add(component => component.Items, Array.Empty<BzsCarouselItem>()));
        Assert.Contains("No items", gallery.Markup);
        Assert.Empty(gallery.FindAll("canvas"));
    }
}
