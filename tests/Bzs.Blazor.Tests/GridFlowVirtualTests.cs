using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowVirtualTests
{
    [Fact]
    public async Task LocalViewportKeepsAKeyedWindowAndResetsAfterTheQueryChanges()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var rows = Enumerable.Range(1, 50_000).Select(id => new Row(id, id % 2 == 0)).ToArray();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, rows)
            .Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.Virtualization, new BzsGridVirtualization(viewportHeight: 240, rowHeight: 40, overscan: 2))
            .Add(g => g.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, [new(25_000, true)]))
            .Add(g => g.ChildContent, Columns));

        Assert.Equal(1, RenderedIds(grid)[0]);
        Assert.InRange(RenderedIds(grid).Length, 6, 11);

        await grid.InvokeAsync(() => grid.Instance.ReportViewportAsync(24_998, 6, 0));
        Assert.Equal(24_997, RenderedIds(grid)[0]);
        Assert.Contains(25_000, RenderedIds(grid));
        Assert.Single(grid.FindAll("tbody input[checked]"));

        await grid.InvokeAsync(() => grid.Instance.ReportViewportAsync(49_995, 13, 0));
        Assert.Equal(50_000, RenderedIds(grid)[^1]);
        Assert.InRange(RenderedIds(grid).Length, 6, 18);

        var filtered = new BzsGridQuery(filters: [new BzsDataGridBooleanFilter("active", true)],
            sorts: [new BzsDataGridSort("id", BzsDataGridSortDirection.Descending)]);
        grid.Render(p => p.Add(g => g.Query, filtered));
        Assert.Equal([50_000, 49_998, 49_996], RenderedIds(grid).Take(3));

        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(searchText: "absent")));
        Assert.Empty(RenderedIds(grid));
        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery()));
        Assert.Equal(1, RenderedIds(grid)[0]);
    }

    private static int[] RenderedIds(IRenderedComponent<BzsDataGrid<Row>> grid) =>
        grid.FindAll("tbody tr:not([aria-hidden])").Where(row => row.Children.Length == 3)
            .Select(row => int.Parse(row.Children[1].TextContent.Trim(), System.Globalization.CultureInfo.InvariantCulture))
            .ToArray();

    private static readonly RenderFragment Columns = builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, "Key", "id");
        builder.AddComponentParameter(2, "Title", "ID");
        builder.AddComponentParameter(3, "ValueSelector", (Func<Row, object?>)(row => row.Id));
        builder.AddComponentParameter(4, "Sortable", true);
        builder.CloseComponent();

        builder.OpenComponent<BzsDataGridColumn<Row>>(5);
        builder.AddComponentParameter(6, "Key", "active");
        builder.AddComponentParameter(7, "Title", "Active");
        builder.AddComponentParameter(8, "ValueSelector", (Func<Row, object?>)(row => row.Active));
        builder.AddComponentParameter(9, "FilterKind", BzsDataGridFilterKind.Boolean);
        builder.CloseComponent();
    };

    private sealed record Row(int Id, bool Active);
}
