using System.Linq.Expressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ChronosColorTests
{
    [Fact]
    public void PickerStagesAValidSwatchAndChannelsUntilConfirmation()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var supplied = "#112233";
        var changes = new List<string?>();
        var cut = context.Render<BzsColorPicker>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<string?>>)(() => supplied))
            .Add(component => component.ValueChanged, changes.Add)
            .Add(component => component.Label, "Brand colour")
            .Add(component => component.Swatches, [new BzsColorSwatch("Blue", "#1020af")]));

        cut.Find("button[aria-haspopup=dialog]").Click();
        cut.FindAll("button").Single(button => button.GetAttribute("aria-label") == "Blue").Click();
        cut.Find("input[type=range]").Change("32");
        Assert.Empty(changes);
        Assert.Equal("#2020AF", cut.Find("[role=dialog] input[type=text]").GetAttribute("value"));

        cut.Find("[role=dialog] input[type=text]").Input("url(unsafe)");
        Assert.Equal("true", cut.Find("[role=dialog] input[type=text]").GetAttribute("aria-invalid"));
        Assert.DoesNotContain(cut.FindAll("rect"), rect => rect.GetAttribute("fill") == "url(unsafe)");
        Assert.True(cut.FindAll("button").Single(button => button.TextContent.Trim() == "Apply colour").HasAttribute("disabled"));

        cut.Find("[role=dialog] input[type=text]").Input("#2020af");
        cut.FindAll("button").Single(button => button.TextContent.Trim() == "Apply colour").Click();
        Assert.Equal("#2020AF", Assert.Single(changes));
        Assert.Empty(cut.FindAll("[role=dialog]"));
        Assert.Contains("#112233", cut.Find("button[aria-haspopup=dialog]").TextContent);
    }
}
