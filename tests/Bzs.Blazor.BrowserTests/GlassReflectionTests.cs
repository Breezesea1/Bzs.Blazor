using Microsoft.Playwright;
using Xunit.Abstractions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GlassReflectionTests(DemoServerFixture server, ITestOutputHelper output) : BrowserGatePageTest
{
    [Fact]
    public async Task TheReleaseLinkAndWorkspaceOptionReflectThePointer()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.GotoAsync(server.Urls.Root(DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("landing-page")).ToHaveAttributeAsync("data-interactive", "true");
        var release = Page.GetByTestId("landing-hero").GetByRole(AriaRole.Link)
            .Filter(new() { HasText = $"v{DemoChrome.Read(false).LatestVersion}" });
        await AssertReflectionAsync(release);

        var workspace = Page.GetByRole(AriaRole.Combobox, new() { Name = "Workspace" });
        await workspace.ClickAsync();
        await Expect(Page.GetByRole(AriaRole.Option, new() { Selected = true })).ToHaveCSSAsync("outline-style", "none");
        await AssertReflectionAsync(Page.GetByRole(AriaRole.Option, new() { Name = "Staging", Exact = true }));
        await Expect(workspace).ToHaveAttributeAsync("aria-expanded", "true");
    }

    [Fact]
    public async Task TheGridColumnMenuSortActionReflectsThePointer()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(1440, 960);
        await Page.GotoAsync(server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");
        var grid = Page.GetByTestId("productivity-workbench-grid");
        await grid.GetByRole(AriaRole.Button, new() { Name = "Review column menu", Exact = true }).ClickAsync();
        var panel = grid.GetByRole(AriaRole.Group, new() { Name = "Review column menu", Exact = true });
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", new System.Text.RegularExpressions.Regex(@"blur\("));
        await AssertReflectionAsync(grid.GetByRole(AriaRole.Button, new() { Name = "Sort ascending", Exact = true }));
    }

    [Fact]
    public async Task GridFilterSelectionMovesTheTintWithoutDrawingAFocusRing()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.ProductivityRenderMode("server", DemoDestinationUrls.English));
        await Expect(Page.GetByTestId("productivity-workbench")).ToHaveAttributeAsync("data-bzs-interactive", "true");
        var grid = Page.GetByTestId("productivity-workbench-grid");
        await grid.GetByRole(AriaRole.Button, new() { Name = "Review column menu", Exact = true }).ClickAsync();
        var contains = grid.GetByRole(AriaRole.Radio, new() { Name = "Contains", Exact = true });
        var excludes = grid.GetByRole(AriaRole.Radio, new() { Name = "Does not contain", Exact = true });
        await Expect(contains).ToBeCheckedAsync();
        var tint = await contains.EvaluateAsync<string>("option => getComputedStyle(option).backgroundColor");
        await Expect(excludes).Not.ToHaveCSSAsync("background-color", tint);
        await Expect(contains).ToHaveCSSAsync("border-color", "rgba(0, 0, 0, 0)");

        await excludes.ClickAsync();
        await Expect(excludes).ToBeCheckedAsync();
        await Expect(excludes).ToHaveCSSAsync("background-color", tint);
        await Expect(contains).Not.ToHaveCSSAsync("background-color", tint);
        await Expect(excludes).ToHaveCSSAsync("border-color", "rgba(0, 0, 0, 0)");
        await Expect(excludes).ToHaveCSSAsync("outline-style", "none");
        await Page.Keyboard.PressAsync("Shift+Tab");
        await Expect(contains).ToBeFocusedAsync();
        await ControlContrast.AssertFocusAsync(contains);
    }

    private async Task AssertReflectionAsync(ILocator control)
    {
        await control.HoverAsync();
        var box = (await control.BoundingBoxAsync())!;
        var left = await CaptureAsync(.15);
        var right = await CaptureAsync(.85);
        Assert.Equal((left.Width, left.Height), (right.Width, right.Height));

        // Sample the top edge on each side, away from the text and rounded corners.
        foreach (var fraction in new[] { .15, .85 })
        {
            var center = (int)(left.Width * fraction);
            var difference = Enumerable.Range(center - 5, 11).Average(x =>
                Enumerable.Range(0, 5).Average(y => (double)Math.Abs(left[x, y].R - right[x, y].R)));
            output.WriteLine($"{control} at {fraction:P0}: red channel change {difference:F2}");
            Assert.True(difference > 1, $"No visible reflection on {control} at {fraction:P0}.");
        }

        async Task<PngScreenshot> CaptureAsync(double fraction)
        {
            await Page.Mouse.MoveAsync(box.X + (float)(box.Width * fraction), box.Y + 2);
            await using var element = await control.ElementHandleAsync();
            await Page.WaitForFunctionAsync("""
                ({ element, fraction }) => {
                    const style = getComputedStyle(element);
                    const x = parseFloat(style.getPropertyValue('--bzs-light-x'));
                    const power = Number(style.getPropertyValue('--bzs-light-power'));
                    return power > 0 && Math.abs(x - fraction * element.getBoundingClientRect().width) < 2;
                }
                """, new { element, fraction }, new() { Timeout = 5_000 });
            return PngScreenshot.Load(await control.ScreenshotAsync(new() { Scale = ScreenshotScale.Css }));
        }
    }
}
