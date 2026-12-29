using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceSpecialTests
{
    [Fact]
    public async Task TreeViewUsesArrowNavigationAndCanDisableArchivedProjects()
    {
        var (preview, setting) = await OpenExampleAsync("tree-view", "Tree view", "Disable the archive");
        var projects = Named(preview, AriaRole.Treeitem, "Projects");
        var design = Named(preview, AriaRole.Treeitem, "Design");
        var archive = Named(preview, AriaRole.Treeitem, "Archive");

        await projects.PressAsync("ArrowRight");
        await Expect(projects).ToHaveAttributeAsync("aria-expanded", "true");
        await projects.PressAsync("ArrowRight");
        await Expect(design).ToBeFocusedAsync();
        await design.PressAsync("Enter");
        await Expect(design).ToHaveAttributeAsync("aria-current", "page");
        await Expect(Text(preview, "Current · Design")).ToBeVisibleAsync();
        await Expect(archive).ToBeEnabledAsync();

        await setting.ClickAsync();
        await Expect(archive).ToBeDisabledAsync();
        await Expect(Text(preview, "Current · Design")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task StepperChangesTheCurrentPanelAndCanLockPublishing()
    {
        var (preview, setting) = await OpenExampleAsync("stepper", "Stepper", "Lock publishing");
        var review = Named(preview, AriaRole.Button, "Review");
        var publish = Named(preview, AriaRole.Button, "Publish");
        await Expect(Text(preview, "Current step · Details")).ToBeVisibleAsync();
        await Expect(publish).ToBeEnabledAsync();
        await review.PressAsync("Space");
        await Expect(review).ToHaveAttributeAsync("aria-current", "step");
        await Expect(Text(preview, "Current step · Review")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(publish).ToBeDisabledAsync();
        await Expect(Text(preview, "Current step · Review")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task AccordionCanKeepTwoSectionsOpen()
    {
        var (preview, setting) = await OpenExampleAsync("accordion", "Accordion", "Allow multiple open sections");
        var shipping = Named(preview, AriaRole.Button, "Shipping");
        var returns = Named(preview, AriaRole.Button, "Returns");
        var shippingPanel = Named(preview, AriaRole.Region, "Shipping");
        var returnsPanel = Named(preview, AriaRole.Region, "Returns");

        await Expect(shippingPanel).ToBeVisibleAsync();
        await returns.PressAsync("Enter");
        await Expect(shippingPanel).ToBeHiddenAsync();
        await Expect(returnsPanel).ToContainTextAsync("Returns are open for 30 days.");

        await setting.ClickAsync();
        await shipping.PressAsync("Space");
        await Expect(shippingPanel).ToBeVisibleAsync();
        await Expect(returnsPanel).ToBeVisibleAsync();
    }

    [Fact]
    public async Task CarouselWrapsAndCanIncludeABonusSlide()
    {
        var (preview, setting) = await OpenExampleAsync("carousel", "Carousel", "Include a bonus slide");
        var next = Named(preview, AriaRole.Button, "Next item");
        await Expect(Named(preview, AriaRole.Group, "Planning")).ToBeVisibleAsync();
        await next.PressAsync("ArrowRight");
        await Expect(Named(preview, AriaRole.Group, "Building")).ToBeVisibleAsync();
        await next.PressAsync("Enter");
        await Expect(Text(preview, "Current slide · Planning")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await next.PressAsync("End");
        await Expect(Named(preview, AriaRole.Group, "Bonus tips")).ToBeVisibleAsync();
        await Expect(Text(preview, "Current slide · Bonus tips")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SplitterUsesTheConfiguredKeyboardStep()
    {
        var (preview, setting) = await OpenExampleAsync("splitter", "Splitter", "Resize in ten-point steps");
        var handle = Named(preview, AriaRole.Separator, "Navigation pane size");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "50");
        await handle.PressAsync("ArrowRight");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "55");
        await Expect(Text(preview, "Navigation · 55%")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await handle.PressAsync("ArrowLeft");
        await Expect(handle).ToHaveAttributeAsync("aria-valuenow", "45");
        await Expect(Text(preview, "Navigation · 45%")).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("splitter reference");
    }
}
