using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class GridVirtualOffsetTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ArrowUpLoadsAndFocusesThePrecedingRecordAtAWindowBoundary(bool sticky)
    {
        BeginBrowserGateTest(sticky ? "sticky" : "nonsticky");
        var (table, viewport) = await OpenAsync(sticky);
        var header = table.GetByRole(AriaRole.Columnheader, new() { Name = "Record", Exact = true });
        var headerHeight = await header.EvaluateAsync<int>("header => header.offsetHeight");
        Assert.Equal(48, headerHeight);
        await viewport.EvaluateAsync("(element, offset) => element.scrollTop = offset",
            400 + (sticky ? 0 : headerHeight));

        var current = Record(table, 11);
        var preceding = Record(table, 10);
        await Expect(current).ToBeInViewportAsync();
        await Expect(preceding).ToHaveCountAsync(0);
        await current.FocusAsync();
        await Page.Keyboard.PressAsync("ArrowUp");

        await Expect(preceding).ToBeFocusedAsync(new() { Timeout = 5000 });
        await Expect(preceding).ToBeInViewportAsync();
        if (sticky)
        {
            var headerBounds = await header.BoundingBoxAsync();
            var cellBounds = await preceding.BoundingBoxAsync();
            Assert.NotNull(headerBounds);
            Assert.NotNull(cellBounds);
            Assert.True(cellBounds.Y >= headerBounds.Y + headerBounds.Height - 1,
                "The focused record should be visible below the sticky header.");
        }
        AssertNoUnexpectedBrowserErrors("Virtual grid keyboard boundary");
    }

    [Fact]
    public async Task AppendingAtTheEndPreservesTheReadingPositionUntilTheUserScrollsAgain()
    {
        BeginBrowserGateTest();
        var (table, viewport) = await OpenAsync(sticky: true);
        await ScrollToEndAsync(viewport);
        var previousLast = Record(table, 100);
        await Expect(previousLast).ToBeInViewportAsync();
        var before = await viewport.EvaluateAsync<double>("element => element.scrollTop");

        await Page.GetByRole(AriaRole.Button, new() { Name = "Append 100 records" }).ClickAsync();
        await Expect(table).ToHaveAttributeAsync("aria-rowcount", "201");
        Assert.Equal(before, await viewport.EvaluateAsync<double>("element => element.scrollTop"));
        await Expect(previousLast).ToBeInViewportAsync();

        await ScrollToEndAsync(viewport);
        await Expect(Record(table, 200)).ToBeInViewportAsync();
        Assert.True(await viewport.EvaluateAsync<bool>(
            "element => element.scrollHeight - element.clientHeight - element.scrollTop <= 1"));
        AssertNoUnexpectedBrowserErrors("Virtual grid append");
    }

    private async Task<(ILocator Table, ILocator Viewport)> OpenAsync(bool sticky)
    {
        await Page.SetViewportSizeAsync(1440, 1000);
        var path = $"test/grid-virtual-offset?culture={DemoDestinationUrls.English}&sticky={sticky}";
        var response = await Page.GotoAsync(new Uri(new Uri(server.Urls.Root()), path).AbsoluteUri);
        Assert.True(response?.Ok ?? false);
        var table = Page.GetByRole(AriaRole.Table, new() { Name = "Virtual records", Exact = true });
        await Expect(table).ToHaveAttributeAsync("data-bzs-grid-keyboard-ready", "true");
        return (table, Page.GetByRole(AriaRole.Region, new() { Name = "Scrollable rows", Exact = true }));
    }

    private static ILocator Record(ILocator table, int id) =>
        table.GetByRole(AriaRole.Cell, new() { Name = $"Record {id}", Exact = true });

    private static Task ScrollToEndAsync(ILocator viewport) =>
        viewport.EvaluateAsync("element => element.scrollTop = element.scrollHeight");
}
