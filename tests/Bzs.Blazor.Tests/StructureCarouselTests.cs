using Bunit;

namespace Bzs.Blazor.Tests;

public sealed class StructureCarouselTests
{
    [Fact]
    public void CarouselRequestsStableIdsAndHasAnAccessibleFallbackWhenTheActiveItemIsRemoved()
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule("./_content/Bzs.Blazor/Components/Carousel/BzsCarousel.razor.js");
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
        var requested = new List<string>();
        var first = new BzsCarouselItem("map", "Depot map");
        var second = new BzsCarouselItem("route", "Route schedule");
        var carousel = context.Render<BzsCarousel>(parameters => parameters
            .Add(component => component.Items, new[] { first, second })
            .Add(component => component.CurrentId, first.Id)
            .Add(component => component.CurrentIdChanged, (string id) => requested.Add(id)));

        carousel.Find("button[aria-label='Next item']").Click();
        Assert.Equal(["route"], requested);
        Assert.Contains("Depot map", carousel.Find("[role='status']").TextContent);
        carousel.Render(parameters => parameters.Add(component => component.Items, new[] { second }));
        Assert.Contains("Route schedule", carousel.Find("[role='status']").TextContent);
        Assert.Equal("true", carousel.Find("button[aria-label='Next item']").GetAttribute("aria-disabled"));
        carousel.Find("button[aria-label='Next item']").Click();
        Assert.Equal(["route"], requested);
        carousel.Render(parameters => parameters.Add(component => component.Items, Array.Empty<BzsCarouselItem>()));
        Assert.Contains("No items", carousel.Find("[role='status']").TextContent);
        Assert.Equal("map", carousel.Instance.CurrentId);
    }
}
