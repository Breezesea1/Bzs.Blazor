using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowLayoutTests
{
    [Fact]
    public async Task ReorderProposesVisibleSlotsAndRetainsHiddenWidthsAndFrozenBoundaries()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new Provider();
        var proposals = new List<BzsGridLayout>();
        var layout = new BzsGridLayout(
            [new("hidden", width: 117, visible: false)],
            ["frozen", "first", "hidden", "last"]);
        var grid = context.Render<BzsDataGrid<string>>(p => p
            .Add(g => g.Provider, provider)
            .Add(g => g.Query, new BzsGridQuery(searchText: "one"))
            .Add(g => g.Layout, layout)
            .Add(g => g.ReorderableColumns, true)
            .Add(g => g.LayoutChanged, proposals.Add)
            .Add(g => g.ItemKey, row => row)
            .Add(g => g.Selection, new BzsGridSelection<string>(BzsDataGridSelectionMode.Multiple, ["one"]))
            .Add(g => g.ChildContent, Columns));

        grid.WaitForAssertion(() => Assert.Equal(1, provider.Calls));
        await grid.InvokeAsync(() => grid.Instance.ReportColumnMovedAsync("first", "frozen"));
        Assert.Empty(proposals);
        await grid.InvokeAsync(() => grid.Instance.ReportColumnMovedAsync("first", "last"));
        Assert.Equal(["frozen", "first", "last"], Headers(grid));
        var accepted = Assert.Single(proposals);
        Assert.Equal(["frozen", "last", "hidden", "first"], accepted.ColumnOrder);
        Assert.Equal(117d, Assert.Single(accepted.Columns).Width);
        grid.Render(p => p.Add(g => g.Layout, accepted));
        Assert.Equal(["frozen", "last", "first"], Headers(grid));
        Assert.Equal(["frozen:one", "last:one", "first:one"], grid.FindAll("tbody td").Skip(1).Select(td => td.TextContent.Trim()));
        Assert.Equal(1, provider.Calls);
        Assert.True(grid.Find("tbody input[type='checkbox']").HasAttribute("checked"));

        grid.Render(p => p.Add(g => g.Layout, new BzsGridLayout([new("hidden", 117, true)], accepted.ColumnOrder)));
        Assert.Equal(["frozen", "last", "hidden", "first"], Headers(grid));
        Assert.Equal(1, provider.Calls);
    }

    private static string[] Headers(IRenderedComponent<BzsDataGrid<string>> grid) =>
        grid.FindAll("thead th").Skip(1).Select(th => th.TextContent.Replace("↔", "", StringComparison.Ordinal).Trim()).ToArray();

    private static readonly RenderFragment Columns = builder =>
    {
        builder.AddContent(0, Column("frozen", static row => $"frozen:{row}", BzsDataGridColumnSticky.Start));
        builder.AddContent(1, Column("first", static row => $"first:{row}"));
        builder.AddContent(2, Column("hidden", static row => $"hidden:{row}"));
        builder.AddContent(3, Column("last", static row => $"last:{row}"));
    };

    private static RenderFragment Column(string key, Func<string, object?> value, BzsDataGridColumnSticky sticky = BzsDataGridColumnSticky.None) => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<string>>(0);
        builder.AddComponentParameter(1, "Key", key);
        builder.AddComponentParameter(2, "Title", key);
        builder.AddComponentParameter(3, "ValueSelector", value);
        builder.AddComponentParameter(4, "Sticky", sticky);
        builder.CloseComponent();
    };

    private sealed class Provider : IBzsDataGridProvider<string>
    {
        public int Calls { get; private set; }

        public ValueTask<BzsDataGridResult<string>> GetItemsAsync(
            BzsDataGridRequest request, CancellationToken cancellationToken)
        {
            Assert.Equal("one", request.SearchText);
            Calls++;
            return ValueTask.FromResult(new BzsDataGridResult<string>(["one"], 1));
        }
    }
}
