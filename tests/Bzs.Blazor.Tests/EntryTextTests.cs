using System.Linq.Expressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class EntryTextTests
{
    [Theory]
    [InlineData(BzsInputUpdateMode.Change)]
    [InlineData(BzsInputUpdateMode.Input)]
    public void TextInputOffersAChangeAndKeepsTheSuppliedValueWhenDeclined(BzsInputUpdateMode mode)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var supplied = "Published";
        var proposals = new List<string?>();
        var cut = context.Render<BzsTextInput>(parameters => parameters
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<string?>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add)
            .Add(component => component.UpdateMode, mode));

        if (mode == BzsInputUpdateMode.Input)
        {
            cut.Find("input").Input("Proposed");
        }
        else
        {
            cut.Find("input").Change("Proposed");
        }

        Assert.Equal(new[] { "Proposed" }, proposals);
        Assert.Equal("Published", cut.Find("input").GetAttribute("value"));
    }
}
