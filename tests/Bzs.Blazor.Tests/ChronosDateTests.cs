using System.Globalization;
using System.Linq.Expressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class ChronosDateTests
{
    [Theory]
    [InlineData("en-US", "2/20/2024", "2/15/2024", "2/9/2024")]
    [InlineData("zh-CN", "2024/2/20", "2024/2/15", "2024/2/9")]
    public void DeclinedDatesRestoreTheSuppliedValueAndUnavailableDatesKeepTheDraft(
        string culture, string proposed, string accepted, string unavailable)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var supplied = new DateOnly(2024, 2, 15);
        var proposals = new List<DateOnly>();
        var cut = context.Render<BzsDateInput<DateOnly>>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<DateOnly>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add)
            .Add(component => component.Label, "Review date")
            .Add(component => component.Description, "Choose a date in February.")
            .Add(component => component.Culture, CultureInfo.GetCultureInfo(culture))
            .Add(component => component.Min, new DateOnly(2024, 2, 10))
            .Add(component => component.Max, new DateOnly(2024, 2, 29)));

        cut.Find("input").Change(proposed);

        Assert.Equal(new DateOnly(2024, 2, 20), Assert.Single(proposals));
        Assert.Equal(accepted, cut.Find("input").GetAttribute("value"));

        cut.Find("input").Change(unavailable);

        Assert.Single(proposals);
        var input = cut.Find("input");
        Assert.Equal(unavailable, input.GetAttribute("value"));
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        Assert.Equal(2, input.GetAttribute("aria-describedby")!.Split(' ').Length);

        cut.Find("input").Change(accepted);

        Assert.Single(proposals);
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
    }
}
