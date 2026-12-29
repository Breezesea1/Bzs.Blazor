using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class StructureSurfaceTests
{
    [Fact]
    public void PanelAndCardNameTheirContentAndKeepActionsAndNamedScrollRegionReachable()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();

        var panel = context.Render<BzsPanel>(parameters => parameters
            .Add(component => component.Title, "Operations")
            .AddChildContent<BzsCard>(card => card
                .Add(component => component.Title, "Weekly review")
                .Add(component => component.Actions, "<button type='button'>Approve</button>")
                .AddChildContent<BzsScrollArea>(scroll => scroll
                    .Add(component => component.AccessibleName, "Recent changes")
                    .AddChildContent<BzsAspectRatio>(ratio => ratio
                        .Add(component => component.Ratio, BzsAspect.Square)
                        .AddChildContent("<img alt='Review map' src='review-map.png'>")))));

        Assert.Single(panel.FindAll("section[aria-labelledby]"));
        var article = panel.Find("article");
        Assert.Equal("Weekly review", panel.Find($"#{article.GetAttribute("aria-labelledby")}").TextContent.Trim());
        Assert.Equal("Approve", article.QuerySelector("button")!.TextContent.Trim());
        Assert.Equal("0", panel.Find("[role='region'][aria-label='Recent changes']").GetAttribute("tabindex"));
        Assert.NotNull(panel.Find("img[alt='Review map']"));
    }
}
