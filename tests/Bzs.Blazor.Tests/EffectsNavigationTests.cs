using Bunit;
using Bzs.Blazor.Effects;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class EffectsNavigationTests
{
    [Fact]
    public void DockKeepsCommandIdentityAndDisabledStateWhenAttractionChanges()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var requests = new List<string>();
        var dock = context.Render<BzsEffectDock>(p => p
            .Add(x => x.AccessibleName, "Studio")
            .Add(x => x.Actions, new BzsDockAction[] { new("play", "Play"), new("stop", "Stop", Disabled: true) })
            .Add(x => x.ActionInvoked, (string id) => requests.Add(id)));

        foreach (var enabled in new[] { true, false })
        {
            dock.Render(p => p.Add(x => x.Attraction, enabled));
            dock.Find("[role=group][aria-label=Studio]");
            var buttons = dock.FindAll("button");
            Assert.Equal("Play", buttons[0].TextContent.Trim());
            buttons[0].Click();
            Assert.True(buttons[1].HasAttribute("disabled"));
            dock.FindAll("button")[1].Click();
        }

        Assert.Equal(["play", "play"], requests);
    }

    [Fact]
    public void PillsExposeOnlyTheAcceptedDestinationAndSkipUnavailableCommands()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        var requests = new List<string>();
        var pills = context.Render<BzsPillNavigation>(p => p
            .Add(x => x.AccessibleName, "Workspace")
            .Add(x => x.Destinations, new BzsDockAction[]
            {
                new("home", "Home"), new("archive", "Archive", Disabled: true), new("news", "News")
            })
            .Add(x => x.Current, "home")
            .Add(x => x.CurrentChanged, (string id) => requests.Add(id)));

        Assert.Equal("Home", pills.Find("nav[aria-label=Workspace] [aria-current=page]").TextContent.Trim());
        pills.FindAll("button")[1].Click();
        pills.FindAll("button")[2].Click();
        Assert.Equal(["news"], requests);
        Assert.Equal("Home", pills.Find("[aria-current=page]").TextContent.Trim());
        pills.Render(p => p.Add(x => x.Current, "news"));
        Assert.Equal("News", pills.Find("[aria-current=page]").TextContent.Trim());
    }

    [Fact]
    public void FluidMenuNamesTheCurrentDestinationAndReportsOneSelection()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var requests = new List<string>();
        var menu = context.Render<BzsFluidMenu>(p => p
            .Add(x => x.Label, "Workspace")
            .Add(x => x.Destinations, new BzsDockAction[] { new("home", "Home"), new("news", "News") })
            .Add(x => x.Current, "home")
            .Add(x => x.CurrentChanged, (string id) => requests.Add(id)));

        var trigger = menu.Find("button[aria-haspopup=menu]");
        Assert.Contains("Home", trigger.TextContent);
        trigger.Click();
        Assert.Equal("Home", menu.Find("[role=menuitemcheckbox][aria-checked=true]").TextContent.Trim());
        menu.Find("[role=menuitemcheckbox][aria-checked=false]").Click();
        Assert.Equal(["news"], requests);
        menu.WaitForAssertion(() => Assert.Empty(menu.FindAll("[role=menu]")));
    }

    [Fact]
    public void CardKeepsNestedActionAvailableWhenAttractionIsRemoved()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var calls = 0;
        var card = context.Render<BzsEffectCard>(p => p.AddChildContent<BzsButton>(button =>
            button.AddChildContent("Save").Add(x => x.Click, () => calls++)));
        card.Find("button").Click();
        card.Render(p => p.Add(x => x.Attraction, false));
        Assert.Equal("Save", card.Find("button").TextContent.Trim());
        card.Find("button").Click();
        Assert.Equal(2, calls);
    }
}
