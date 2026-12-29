using System.Globalization;
using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ChronosTimeTests
{
    [Fact]
    public void CorrectingTimeToItsOriginalValueCommitsTheDateEditedAlongsideIt()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        DateTime? supplied = new DateTime(2024, 2, 10, 14, 35, 0);
        var changes = new List<DateTime?>();
        var cut = context.Render<BzsDateTimeInput>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<DateTime?>>)(() => supplied))
            .Add(component => component.ValueChanged, changes.Add)
            .Add(component => component.Culture, CultureInfo.GetCultureInfo("en-US")));

        cut.FindAll("input")[1].Change("14:");
        cut.FindAll("input")[0].Change("3/2/2024");
        Assert.Empty(changes);

        cut.FindAll("input")[1].Change("2:35 PM");

        Assert.Equal(new DateTime(2024, 3, 2, 14, 35, 0), Assert.Single(changes));
    }

    [Fact]
    public void CombinedDateTimeKeepsBothPartsAcrossEditsAndReportsIncompleteDrafts()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        DateTime? supplied = new DateTime(2024, 2, 10, 14, 35, 0, DateTimeKind.Unspecified);
        var changes = new List<DateTime?>();
        var cut = context.Render<BzsDateTimeInput>(Parameters);

        cut.Find("input[role=combobox]").Change("2/12/2024");
        Assert.Equal(new DateTime(2024, 2, 12, 14, 35, 0), Assert.Single(changes));
        supplied = changes[0];
        cut.Render(Parameters);

        cut.FindAll("input")[1].Change("");
        Assert.Single(changes);
        Assert.Contains("Enter both", cut.Find("[role=alert]").TextContent);

        cut.FindAll("input")[1].Change("4:20 PM");
        Assert.Equal(new DateTime(2024, 2, 12, 16, 20, 0), changes[1]);
        Assert.Empty(cut.FindAll("[role=alert]"));

        void Parameters(ComponentParameterCollectionBuilder<BzsDateTimeInput> parameters) => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<DateTime?>>)(() => supplied))
            .Add(component => component.ValueChanged, changes.Add)
            .Add(component => component.Culture, CultureInfo.GetCultureInfo("en-US"));
    }

    [Theory]
    [InlineData("en-US", "2:35 PM")]
    [InlineData("zh-CN", "14:35")]
    public void TimeProposesMinutesAndRetainsInvalidTextForCorrection(string culture, string entered)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        TimeOnly? supplied = new TimeOnly(9, 15);
        var suppliedText = supplied.Value.ToString("t", CultureInfo.GetCultureInfo(culture));
        var changes = new List<TimeOnly?>();
        var cut = context.Render<BzsTimeInput>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<TimeOnly?>>)(() => supplied))
            .Add(component => component.ValueChanged, changes.Add)
            .Add(component => component.Culture, CultureInfo.GetCultureInfo(culture)));

        cut.Find("input").Input("14:");
        cut.Find("input").Change("14:");
        Assert.Empty(changes);
        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Equal("14:", cut.Find("input").GetAttribute("value"));

        cut.Find("input").KeyDown("Escape");
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Equal(suppliedText, cut.Find("input").GetAttribute("value"));

        cut.Find("input").Input(entered);
        cut.Find("input").Change(entered);
        Assert.Equal(new TimeOnly(14, 35), Assert.Single(changes));
        Assert.Equal(suppliedText, cut.Find("input").GetAttribute("value"));
    }
}
