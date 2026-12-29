using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor.Tests;

public sealed class CommandControlsSplitTests
{
    [Fact]
    public async Task PrimaryAndAlternativeRequestsRemainIndependentAndControlled()
    {
        using var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddBzsBlazor();
        var primaryCalls = 0;
        var alternativeCalls = 0;
        var requests = new List<bool>();
        var cut = context.Render<BzsSplitButton>(parameters => parameters
            .Add(split => split.PrimaryContent, "Save draft")
            .Add(split => split.PrimaryClick, _ => primaryCalls++)
            .Add(split => split.MenuAccessibleName, "More save options")
            .Add(split => split.OpenChanged, value => requests.Add(value))
            .Add(split => split.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<BzsMenuItem>(0);
                builder.AddAttribute(1, nameof(BzsMenuItem.Text), "Save a copy");
                builder.AddAttribute(2, nameof(BzsMenuItem.Activated), EventCallback.Factory.Create(this, () => alternativeCalls++));
                builder.CloseComponent();
            })));

        var primary = cut.Find("button:not([aria-haspopup])");
        var more = cut.Find("button[aria-label='More save options']");
        await primary.ClickAsync(new MouseEventArgs());
        Assert.Equal(1, primaryCalls);
        Assert.Empty(requests);

        await more.ClickAsync(new MouseEventArgs());
        Assert.Equal([true], requests);
        Assert.Empty(cut.FindAll("[role='menu']"));
        Assert.Equal("false", more.GetAttribute("aria-expanded"));

        cut.Render(parameters => parameters
            .Add(split => split.PrimaryDisabled, true)
            .Add(split => split.Open, true));
        primary = cut.Find("button:not([aria-haspopup]):not([role])");
        Assert.True(primary.HasAttribute("disabled"));
        await primary.ClickAsync(new MouseEventArgs());
        await cut.Find("[role='menuitem']").ClickAsync(new MouseEventArgs());
        Assert.Equal(1, alternativeCalls);
        Assert.Equal([true, false], requests);
        Assert.Single(cut.FindAll("[role='menu']"));

        cut.Render(parameters => parameters
            .Add(split => split.PrimaryDisabled, false)
            .Add(split => split.MenuDisabled, true)
            .Add(split => split.Open, false));
        more = cut.Find("button[aria-label='More save options']");
        Assert.True(more.HasAttribute("disabled"));
        await more.ClickAsync(new MouseEventArgs());
        await cut.Find("button:not([aria-haspopup])").ClickAsync(new MouseEventArgs());
        Assert.Equal(2, primaryCalls);
        Assert.Equal(1, alternativeCalls);
        Assert.Equal([true, false], requests);
    }
}
