using System.Linq.Expressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class EntryMultilineTests
{
    [Fact]
    public void DeclinedMultilineEditKeepsTheSuppliedLineBreaks()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var supplied = "First line\nSecond line";
        var proposals = new List<string?>();
        var cut = context.Render<BzsTextArea>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<string?>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add));

        cut.Find("textarea").Change("New line\nAnother line");

        Assert.Equal(new[] { "New line\nAnother line" }, proposals);
        Assert.Equal("First line\nSecond line", cut.Find("textarea").GetAttribute("value"));
    }

    [Fact]
    public void DeclinedPasswordEditKeepsTheSuppliedValue()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var supplied = "Published secret";
        var proposals = new List<string?>();
        var cut = context.Render<BzsPasswordInput>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<string?>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add));

        cut.Find("input").Change("New secret");

        Assert.Equal(new[] { "New secret" }, proposals);
        Assert.Equal("Published secret", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void StandaloneNumberKeepsItsParseErrorUntilACorrectionAndRestoresDeclinedValue()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var supplied = 8;
        var proposals = new List<int>();
        var cut = context.Render<BzsNumberInput<int>>(parameters => parameters
            .Add(component => component.Label, "Seats")
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<int>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add));

        cut.Find("input").Change("1.5");

        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));
        Assert.NotEmpty(cut.Find("[role='alert']").TextContent);
        Assert.Empty(proposals);

        cut.Find("input").Change("12");

        Assert.Equal(new[] { 12 }, proposals);
        Assert.Equal("8", cut.Find("input").GetAttribute("value"));
        Assert.Null(cut.Find("input").GetAttribute("aria-invalid"));
        Assert.Empty(cut.FindAll("[role='alert']"));
    }
}
