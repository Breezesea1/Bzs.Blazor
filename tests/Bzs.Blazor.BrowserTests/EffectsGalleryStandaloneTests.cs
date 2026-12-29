using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class EffectsGalleryStandaloneTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task ChineseGalleryStartsWithoutMotionAndKeepsOrientationOnTouchAndResize()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new()
        {
            HasTouch = true,
            ViewportSize = new() { Width = 390, Height = 844 },
            ReducedMotion = ReducedMotion.Reduce,
        });
        await page.GotoAsync(new Uri(new Uri(server.Urls.Root()), "labs/effects").AbsoluteUri);
        var lab = page.GetByRole(AriaRole.Region, new() { Name = "图形效果对比", Exact = true });
        var gallery = lab.GetByRole(AriaRole.Region, new() { Name = "信号画廊" });
        var scene = lab.GetByRole(AriaRole.Combobox, new() { Name = "图形场景" });
        await scene.SelectOptionAsync("Gallery");
        await lab.GetByRole(AriaRole.Button, new() { Name = "开始对比" }).PressAsync("Enter");

        var status = gallery.GetByRole(AriaRole.Status);
        var slide = gallery.GetByRole(AriaRole.Group, new() { Name = "港湾", Exact = true });
        await Expect(status).ToContainTextAsync("港湾");
        await Expect(lab.Locator("canvas")).ToBeHiddenAsync();
        await Expect(lab.GetByRole(AriaRole.Group, new() { Name = "场景测量" }).GetByRole(AriaRole.Status)).ToContainTextAsync("已暂停");
        await slide.ScrollIntoViewIfNeededAsync();
        var bounds = (await slide.BoundingBoxAsync())!;
        if (page.Context.Browser!.BrowserType.Name == "chromium")
        {
            await StructureTouch.SwipeAsync(page, bounds.X + bounds.Width * .8, bounds.Y + bounds.Height * .5,
                bounds.X + bounds.Width * .2, bounds.Y + bounds.Height * .5);
        }
        else
        {
            await slide.DispatchEventAsync("pointerdown", new { pointerType = "touch", pointerId = 1, isPrimary = true, clientX = 200, clientY = 60 });
            await slide.DispatchEventAsync("pointerup", new { pointerType = "touch", pointerId = 1, isPrimary = true, clientX = 70, clientY = 60 });
        }

        await Expect(status).ToContainTextAsync("信标");
        await page.SetViewportSizeAsync(500, 880);
        var resized = (await gallery.GetByRole(AriaRole.Group, new() { Name = "信标", Exact = true }).BoundingBoxAsync())!;
        Assert.True(resized.Width > bounds.Width);
        Assert.InRange(resized.Width / resized.Height, 1.75f, 1.81f);
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));

        var axe = await page.RunCatalogAxeAsync();
        Assert.DoesNotContain(axe.Violations, violation => violation.Impact is "critical" or "serious");
        AssertNoUnexpectedBrowserErrors("standalone reduced-motion gallery");
    }
}
