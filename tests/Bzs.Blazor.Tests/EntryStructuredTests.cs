using System.Linq.Expressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class EntryStructuredTests
{
    [Fact]
    public void MaskedInputProposesUnformattedCharactersAndRestoresADeclinedChange()
    {
        using var context = CreateContext();
        var supplied = "1234";
        var proposals = new List<string?>();
        var cut = context.Render<BzsMaskedInput>(parameters => parameters
            .Add(component => component.Mask, "00-00")
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<string?>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add));

        cut.Find("input").Input("98-a76");

        Assert.Equal(new[] { "9876" }, proposals);
        Assert.Equal("12-34", cut.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void PinUsesOneNamedInputAndReadOnlySuppressesProposals()
    {
        using var context = CreateContext();
        var supplied = "1234";
        var proposals = new List<string?>();
        var cut = context.Render<BzsPinInput>(parameters => parameters
            .Add(component => component.Length, 4)
            .Add(component => component.Name, "profile.pin")
            .Add(component => component.ReadOnly, true)
            .Add(component => component.Value, supplied)
            .Add(component => component.ValueExpression, (Expression<Func<string?>>)(() => supplied))
            .Add(component => component.ValueChanged, proposals.Add));

        cut.Find("input").Input("9876");

        Assert.Empty(proposals);
        var input = Assert.Single(cut.FindAll("input"));
        Assert.Equal("profile.pin", input.GetAttribute("name"));
        Assert.Equal("1234", input.GetAttribute("value"));
        Assert.Equal("numeric", input.GetAttribute("inputmode"));
        Assert.True(input.HasAttribute("readonly"));
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }
}
