using Bunit;

namespace Bzs.Blazor.Tests;

public sealed class StructureSplitterTests
{
    [Fact]
    public void SplitterNamesTheSeparatorAndClampsTheAcceptedSizeWhenConstraintsChange()
    {
        using var context = new BunitContext();
        var module = context.JSInterop.SetupModule("./_content/Bzs.Blazor/Components/Splitter/BzsSplitter.razor.js");
        module.SetupVoid("attach", _ => true).SetVoidResult();
        module.SetupVoid("detach", _ => true).SetVoidResult();
        var splitter = context.Render<BzsSplitter>(parameters => parameters
            .Add(component => component.AccessibleName, "Resize dispatch panes")
            .Add(component => component.FirstPaneSize, 35)
            .Add(component => component.MinimumFirstPaneSize, 40)
            .Add(component => component.MaximumFirstPaneSize, 65)
            .Add(component => component.Orientation, BzsSplitterOrientation.Vertical)
            .Add(component => component.Toolbar, "<button type='button'>Review</button>")
            .Add(component => component.FirstPane, "<p>Pickups</p>")
            .Add(component => component.SecondPane, "<p>Deliveries</p>"));

        var separator = splitter.Find("[role='separator']");
        Assert.Equal("Resize dispatch panes", separator.GetAttribute("aria-label"));
        Assert.Equal("horizontal", separator.GetAttribute("aria-orientation"));
        Assert.Equal("40", separator.GetAttribute("aria-valuemin"));
        Assert.Equal("65", separator.GetAttribute("aria-valuemax"));
        Assert.Equal("40", separator.GetAttribute("aria-valuenow"));
        var firstPaneId = separator.GetAttribute("aria-controls");
        Assert.Equal("Pickups", splitter.Find($"#{firstPaneId}").TextContent.Trim());
        Assert.Equal(35, splitter.Instance.FirstPaneSize);
    }
}
