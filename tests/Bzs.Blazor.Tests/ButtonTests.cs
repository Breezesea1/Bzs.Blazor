using Bunit;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor.Tests;

public sealed class ButtonTests
{
    [Fact]
    public void ButtonInvokesClickAndPreservesItsNativeSubmitType()
    {
        using var context = new BunitContext();
        var clickCount = 0;

        var cut = context.Render<BzsButton>(parameters => parameters
            .Add(component => component.Type, BzsButtonType.Submit)
            .Add(component => component.StartIcon, BzsIcons.Check)
            .Add(component => component.EndIcon, BzsIcons.ChevronRight)
            .Add(component => component.Click, (MouseEventArgs _) => clickCount++)
            .Add(component => component.ChildContent, "Save"));

        var button = cut.Find("button");
        Assert.Equal("submit", button.GetAttribute("type"));
        Assert.Equal(2, cut.FindAll("svg").Count);

        button.Click();

        Assert.Equal(1, clickCount);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void DisabledOrLoadingButtonSuppressesClick(bool disabled, bool loading)
    {
        using var context = new BunitContext();
        var clickCount = 0;

        var cut = context.Render<BzsButton>(parameters => parameters
            .Add(component => component.Disabled, disabled)
            .Add(component => component.Loading, loading)
            .Add(component => component.Click, (MouseEventArgs _) => clickCount++)
            .Add(component => component.ChildContent, "Save"));

        var button = cut.Find("button");
        Assert.True(button.HasAttribute("disabled"));
        Assert.Equal(loading ? "true" : null, button.GetAttribute("aria-busy"));

        button.Click();

        Assert.Equal(0, clickCount);
    }

    [Fact]
    public void IconOnlyButtonRequiresAndUsesAnAccessibleName()
    {
        using var context = new BunitContext();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            context.Render<BzsButton>(parameters => parameters
                .Add(component => component.StartIcon, BzsIcons.Close)));
        Assert.Contains("AccessibleName", exception.Message, StringComparison.Ordinal);

        var cut = context.Render<BzsButton>(parameters => parameters
            .Add(component => component.StartIcon, BzsIcons.Close)
            .Add(component => component.AccessibleName, "Close dialog")
            .Add(component => component.AdditionalAttributes, new Dictionary<string, object>
            {
                ["aria-describedby"] = "dialog-help",
                ["data-action"] = "close",
            }));

        var button = cut.Find("button");
        Assert.Equal("Close dialog", button.GetAttribute("aria-label"));
        Assert.Equal("dialog-help", button.GetAttribute("aria-describedby"));
        Assert.Equal("close", button.GetAttribute("data-action"));
    }

    [Theory]
    [InlineData(BzsButtonVariant.Primary, BzsSize.Small, "primary", "small")]
    [InlineData(BzsButtonVariant.Secondary, BzsSize.Medium, "secondary", "medium")]
    [InlineData(BzsButtonVariant.Outline, BzsSize.Large, "outline", "large")]
    [InlineData(BzsButtonVariant.Ghost, BzsSize.Medium, "ghost", "medium")]
    [InlineData(BzsButtonVariant.Outline, BzsSize.ExtraLarge, "outline", "extra-large")]
    public void ButtonReportsItsSemanticVariantAndSize(
        BzsButtonVariant variant,
        BzsSize size,
        string expectedVariant,
        string expectedSize)
    {
        using var context = new BunitContext();

        var cut = context.Render<BzsButton>(parameters => parameters
            .Add(component => component.Variant, variant)
            .Add(component => component.Size, size)
            .Add(component => component.ChildContent, "Action"));

        var button = cut.Find("button");
        Assert.Equal(expectedVariant, button.GetAttribute("data-bzs-variant"));
        Assert.Equal(expectedSize, button.GetAttribute("data-bzs-size"));
    }

    [Fact]
    public void DestructiveIntentIsIndependentOfTreatmentSizeAndDensity()
    {
        using var context = new BunitContext();
        var cut = context.Render<BzsButton>(parameters => parameters
            .Add(x => x.ChildContent, "Remove")
            .Add(x => x.Variant, BzsButtonVariant.Outline)
            .Add(x => x.Color, BzsColor.Error)
            .Add(x => x.Size, BzsSize.ExtraSmall)
            .Add(x => x.Shape, BzsShape.Pill)
            .Add(x => x.Material, BzsMaterial.Solid)
            .Add(x => x.Density, BzsDensity.Comfortable));
        var button = cut.Find("button");
        Assert.Equal("extra-small", button.GetAttribute("data-bzs-size"));
        cut.Render(parameters => parameters.Add(x => x.Size, BzsSize.Large));
        Assert.Equal("Remove", button.TextContent.Trim());
        Assert.Equal("large", button.GetAttribute("data-bzs-size"));
        Assert.Equal("error", button.GetAttribute("data-bzs-color"));
        Assert.Equal("outline", button.GetAttribute("data-bzs-variant"));
        Assert.Equal("pill", button.GetAttribute("data-bzs-shape"));
        Assert.Equal("solid", button.GetAttribute("data-bzs-material"));
        Assert.Equal("comfortable", button.GetAttribute("data-bzs-density"));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            cut.Render(parameters => parameters.Add(x => x.Shape, (BzsShape)99)));
    }

    [Fact]
    public async Task PendingClickCannotReenterAndAllowsAnotherActionAfterCompletion()
    {
        using var context = new BunitContext();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var count = 0;
        var cut = context.Render<BzsButton>(parameters => parameters
            .Add(p => p.ChildContent, "Confirm")
            .Add(p => p.Click, async () =>
            {
                count++;
                await release.Task;
            }));

        var first = cut.Find("button").ClickAsync(new MouseEventArgs());
        cut.WaitForAssertion(() => Assert.Equal(1, count));
        var second = cut.Find("button").ClickAsync(new MouseEventArgs());
        release.TrySetResult();
        await Task.WhenAll(first, second);
        Assert.Equal(1, count);
        await cut.Find("button").ClickAsync(new MouseEventArgs());
        Assert.Equal(2, count);
    }

    [Fact]
    public void IconOnlyButtonAcceptsAnExternalLabel()
    {
        using var context = new BunitContext();

        var cut = context.Render<BzsButton>(parameters => parameters
            .Add(component => component.StartIcon, BzsIcons.Close)
            .Add(component => component.AdditionalAttributes, new Dictionary<string, object>
            {
                ["aria-labelledby"] = "close-label",
            }));

        var button = cut.Find("button");
        Assert.Equal("close-label", button.GetAttribute("aria-labelledby"));
        Assert.Null(button.GetAttribute("aria-label"));
    }
}
