using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor.Tests;

public sealed class CommandControlsTests
{
    [Fact]
    public void CommandAreaRendersHeadingNavigationAndIndependentlyNamedActions()
    {
        using var context = new BunitContext();
        var enabled = 0;
        var disabled = 0;
        var cut = context.Render<BzsButtonGroup>(parameters => parameters
            .Add(group => group.AccessibleName, "Report actions")
            .Add(group => group.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<BzsTypography>(0);
                builder.AddAttribute(1, nameof(BzsTypography.HeadingLevel), 2);
                builder.AddAttribute(2, nameof(BzsTypography.ChildContent), (RenderFragment)(content =>
                    content.AddContent(0, "Review report")));
                builder.CloseComponent();
                builder.OpenComponent<BzsTypography>(3);
                builder.AddAttribute(4, nameof(BzsTypography.Supporting), true);
                builder.AddAttribute(5, nameof(BzsTypography.ChildContent), (RenderFragment)(content =>
                    content.AddContent(0, "Available commands")));
                builder.CloseComponent();
                builder.OpenComponent<BzsLink>(6);
                builder.AddAttribute(7, nameof(BzsLink.Href), "/reports");
                builder.AddAttribute(8, nameof(BzsLink.ChildContent), (RenderFragment)(content =>
                    content.AddContent(0, "Open reports")));
                builder.CloseComponent();
                builder.OpenComponent<BzsIconButton>(9);
                builder.AddAttribute(10, nameof(BzsIconButton.Icon), BzsIcons.Refresh);
                builder.AddAttribute(11, nameof(BzsIconButton.AccessibleName), "Refresh");
                builder.AddAttribute(12, nameof(BzsIconButton.Click), EventCallback.Factory.Create<MouseEventArgs>(this, () => enabled++));
                builder.CloseComponent();
                builder.OpenComponent<BzsIconButton>(13);
                builder.AddAttribute(14, nameof(BzsIconButton.Icon), BzsIcons.Close);
                builder.AddAttribute(15, nameof(BzsIconButton.AccessibleName), "Delete");
                builder.AddAttribute(16, nameof(BzsIconButton.Disabled), true);
                builder.AddAttribute(17, nameof(BzsIconButton.Click), EventCallback.Factory.Create<MouseEventArgs>(this, () => disabled++));
                builder.CloseComponent();
            })));

        var group = cut.Find("[role='group'][aria-label='Report actions']");
        Assert.Equal("Review report", group.QuerySelector("h2")?.TextContent);
        Assert.Equal("Available commands", group.QuerySelector("p")?.TextContent);
        var link = cut.Find("a");
        Assert.Equal("/reports", link.GetAttribute("href"));
        Assert.Equal("Open reports", link.TextContent);
        var refresh = cut.Find("button[aria-label='Refresh']");
        Assert.Equal("button", refresh.GetAttribute("type"));
        Assert.NotNull(refresh.QuerySelector("svg[aria-hidden='true']"));
        refresh.Click();
        var delete = cut.Find("button[aria-label='Delete']");
        Assert.True(delete.HasAttribute("disabled"));
        delete.Click();
        Assert.Equal(1, enabled);
        Assert.Equal(0, disabled);
    }
}
