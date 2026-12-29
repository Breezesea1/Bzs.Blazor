using System.Linq.Expressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class MixedMaskTests
{
    [Theory]
    [InlineData("AA-00", "ME-42", "M-42", "MX-42")]
    [InlineData("AA00", "ME42", "M42", "MX42")]
    [InlineData(@"AA\A00", "MEA42", "MA42", "MXA42")]
    public void MixedDraftsRoundTripAsUnmaskedProposals(string mask, string initial, string draft, string corrected)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        string? accepted = "ME42";
        var proposals = new List<string?>();
        var cut = context.Render<BzsMaskedInput>(parameters => parameters
            .Add(component => component.Mask, mask)
            .Add(component => component.Value, accepted)
            .Add(component => component.ValueExpression, (Expression<Func<string?>>)(() => accepted))
            .Add(component => component.ValueChanged, proposals.Add));

        Assert.Equal(initial, cut.Find("input").GetAttribute("value"));
        cut.Find("input").Input(draft);
        Assert.Equal("M42", Assert.Single(proposals));
        Assert.Equal(initial, cut.Find("input").GetAttribute("value"));

        accepted = proposals[0];
        cut.Render(parameters => parameters.Add(component => component.Value, accepted));
        Assert.Equal(draft, cut.Find("input").GetAttribute("value"));
        Assert.Equal("true", cut.Find("input").GetAttribute("aria-invalid"));

        cut.Find("input").Input(corrected);
        Assert.Equal(new[] { "M42", "MX42" }, proposals);
        accepted = proposals[1];
        cut.Render(parameters => parameters.Add(component => component.Value, accepted));
        Assert.Equal(corrected, cut.Find("input").GetAttribute("value"));
        Assert.NotEqual("true", cut.Find("input").GetAttribute("aria-invalid"));
    }
}
