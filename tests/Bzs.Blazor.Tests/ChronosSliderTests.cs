using System.Linq.Expressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ChronosSliderTests
{
    [Fact]
    public void SliderRejectsAnOffStepEditAndRestoresTheSuppliedValueAfterADecline()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var supplied = 10m;
        var proposals = new List<decimal>();
        var cut = context.Render<BzsSlider>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<decimal>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add)
            .Add(component => component.Min, 0m)
            .Add(component => component.Max, 25m)
            .Add(component => component.Step, 5m));

        cut.Find("input").Change("12");
        Assert.Empty(proposals);
        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Equal("10", cut.Find("input").GetAttribute("value"));

        cut.Find("input").Change("15");
        Assert.Equal(15m, Assert.Single(proposals));
        Assert.Equal("10", cut.Find("input").GetAttribute("value"));
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
    }

    [Fact]
    public void MovingAnEndpointPastTheOtherProposesAClampedRange()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var supplied = new BzsSliderRange(10m, 15m);
        var proposals = new List<BzsSliderRange>();
        var cut = context.Render<BzsRangeSlider>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<BzsSliderRange>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add)
            .Add(component => component.Min, 0m)
            .Add(component => component.Max, 25m)
            .Add(component => component.Step, 5m));

        cut.FindAll("input")[0].Change("20");
        Assert.Equal(new BzsSliderRange(15m, 15m), Assert.Single(proposals));
        Assert.Equal(new[] { "10", "15" }, cut.FindAll("input").Select(input => input.GetAttribute("value")));
    }
}
