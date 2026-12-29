using System.Globalization;
using System.Linq.Expressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ChronosRangeTests
{
    [Fact]
    public void ReversedAndIncompleteRangesWaitForCorrectionBeforeOneCrossMonthProposal()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        BzsDateRange? supplied = new BzsDateRange(new DateOnly(2024, 2, 12), new DateOnly(2024, 2, 20));
        var changes = new List<BzsDateRange?>();
        var cut = context.Render<BzsDateRangeInput>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<BzsDateRange?>>)(() => supplied))
            .Add(component => component.ValueChanged, changes.Add)
            .Add(component => component.Culture, CultureInfo.GetCultureInfo("en-US")));

        cut.FindAll("input")[0].Change("3/5/2024");
        Assert.Empty(changes);
        Assert.Contains("on or before", cut.Find("[role=alert]").TextContent);
        Assert.Equal("3/5/2024", cut.FindAll("input")[0].GetAttribute("value"));

        cut.FindAll("input")[1].Change("");
        Assert.Empty(changes);
        Assert.Contains("both", cut.Find("[role=alert]").TextContent);

        cut.FindAll("input")[1].Change("4/7/2024");
        Assert.Equal(new BzsDateRange(new DateOnly(2024, 3, 5), new DateOnly(2024, 4, 7)), Assert.Single(changes));
        Assert.Equal("2/12/2024", cut.FindAll("input")[0].GetAttribute("value"));
        Assert.Equal("2/20/2024", cut.FindAll("input")[1].GetAttribute("value"));
    }
}
