using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridAnalysisTests
{
    private sealed record Row(int Id, string Name, string? Area, decimal Amount, IReadOnlyList<Row>? Children = null);

    [Fact]
    public void GroupTotalsUseTheFilteredQueryAcrossPagesAndMissingKeysHaveTheirOwnGroup()
    {
        using var context = CreateContext();
        var items = new[] { new Row(1, "Cable", "North", 12), new Row(2, "Board", null, 11),
            new Row(3, "Clamp", "North", 10), new Row(4, "Cable spare", null, 3), new Row(5, "Case", "North", 8) };
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, items).Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.Query, new BzsGridQuery(pageSize: 2))
            .Add(g => g.Grouping, new BzsDataGridGrouping<Row>(row => row.Area))
            .Add(g => g.ChildContent, Columns));

        var group = grid.Find("th[scope=row]");
        Assert.Contains("North (3)", group.TextContent);
        Assert.Equal("30", group.QuerySelector("dd")?.TextContent.Trim());
        Assert.Equal(new[] { "Cable", "Clamp" }, Names(grid));
        group.QuerySelector("button")!.Click();
        Assert.Empty(Names(grid));
        Assert.Equal("false", grid.Find("th[scope=row] button").GetAttribute("aria-expanded"));
        grid.Find("th[scope=row] button").Click();
        Assert.Equal(new[] { "Cable", "Clamp" }, Names(grid));

        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(page: 2, pageSize: 2)));
        Assert.Contains("North (3)", grid.Find("th[scope=row]").TextContent);
        var missing = grid.FindAll("th[scope=row]")[1];
        Assert.Contains("No group value (2)", missing.TextContent);
        Assert.Equal("14", missing.QuerySelector("dd")?.TextContent.Trim());

        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(searchText: "spare", pageSize: 2)));
        Assert.Single(grid.FindAll("th[scope=row]"));
        Assert.Contains("No group value (1)", grid.Find("th[scope=row]").TextContent);
        Assert.Equal("3", grid.Find("th[scope=row] dd").TextContent.Trim());
        Assert.Equal(new[] { "Cable spare" }, Names(grid));
        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(pageSize: 2)));
        Assert.Equal("30", grid.Find("th[scope=row] dd").TextContent.Trim());
    }

    [Fact]
    public void TreeExpansionAndDetailsUseDistinctRecordKeysAfterADataRefresh()
    {
        using var context = CreateContext();
        var items = new[]
        {
            new Row(1, "Warehouse", null, 10, [new Row(11, "Shelf", null, 6, [new Row(111, "Bin", null, 6)])]),
            new Row(2, "Shop", null, 20, [new Row(21, "Counter", null, 20)]),
        };
        IReadOnlyList<object?>? proposed = null;
        IReadOnlyList<object?>? details = null;
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, items).Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.TreeChildren, row => row.Children)
            .Add(g => g.RowAccessibleName, row => row.Name)
            .Add(g => g.ExpandedTreeItemKeysChanged, keys => proposed = keys)
            .Add(g => g.ExpandedItemKeysChanged, keys => details = keys)
            .Add(g => g.DetailTemplate, row => builder => builder.AddContent(0, $"Detail for {row.Id}: {row.Amount}"))
            .Add(g => g.ExpandedTreeItemKeys, new object?[] { 1, 11 })
            .Add(g => g.ChildContent, Columns));

        Assert.Equal("treegrid", grid.Find("table").GetAttribute("role"));
        Assert.Contains("Bin", grid.Find("tr[aria-level='3']").TextContent);
        Assert.Null(grid.Find("tr[aria-level='3']").GetAttribute("aria-expanded"));
        Assert.Empty(grid.FindAll("button[aria-label='Show details for Counter']"));
        grid.Find("button[aria-label='Expand Shop']").Click();
        Assert.Equal(new object?[] { 1, 11, 2 }, proposed);
        grid.Render(p => p.Add(g => g.ExpandedTreeItemKeys, proposed!));
        grid.Find("button[aria-label='Show details for Counter']").Click();
        Assert.Equal(new object?[] { 21 }, details);
        grid.Render(p => p.Add(g => g.ExpandedItemKeys, details!).Add(g => g.Items, items.Reverse().ToArray()));
        Assert.Contains("Detail for 21: 20", grid.Find("tbody").TextContent);

        grid.Find("button[aria-label='Collapse Warehouse']").Click();
        grid.Render(p => p.Add(g => g.ExpandedTreeItemKeys, proposed!));
        Assert.DoesNotContain("Bin", grid.Find("tbody").TextContent);
        Assert.Contains("Detail for 21: 20", grid.Find("tbody").TextContent);
    }

    [Fact]
    public void ProviderGroupTotalsStayOnTheAcceptedPageAfterARequestFailure()
    {
        using var context = CreateContext();
        var provider = new GroupProvider();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Provider, provider).Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.Query, new BzsGridQuery(pageSize: 2))
            .Add(g => g.Grouping, new BzsDataGridGrouping<Row>(row => row.Area))
            .Add(g => g.ChildContent, Columns));

        grid.WaitForAssertion(() => Assert.Contains("North (2)", grid.Find("th[scope=row]").TextContent));
        Assert.Equal("22", grid.Find("th[scope=row] dd").TextContent.Trim());
        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(page: 2, pageSize: 2)));
        grid.WaitForAssertion(() => Assert.Contains("Data could not be loaded", grid.Find("[role=alert]").TextContent));
        Assert.Equal("22", grid.Find("th[scope=row] dd").TextContent.Trim());
        Assert.Equal(new[] { "Cable", "Clamp" }, Names(grid));

        grid.Find("[role=alert] button").Click();
        grid.WaitForAssertion(() => Assert.Contains("No group value (1)", grid.Find("th[scope=row]").TextContent));
        Assert.Equal("3", grid.Find("th[scope=row] dd").TextContent.Trim());
        Assert.Equal(new[] { "Cable spare" }, Names(grid));
    }

    private sealed class GroupProvider : IBzsDataGridProvider<Row>
    {
        private bool _failed;

        public ValueTask<BzsDataGridResult<Row>> GetItemsAsync(BzsDataGridRequest request, CancellationToken cancellationToken)
        {
            if (request.Page == 1)
            {
                return ValueTask.FromResult(new BzsDataGridResult<Row>([new Row(1, "Cable", "North", 12),
                    new Row(2, "Clamp", "North", 10)], totalCount: 3));
            }
            if (!_failed)
            {
                _failed = true;
                return ValueTask.FromException<BzsDataGridResult<Row>>(new InvalidOperationException("Page request failed."));
            }
            return ValueTask.FromResult(new BzsDataGridResult<Row>([new Row(3, "Cable spare", null, 3)], totalCount: 3));
        }
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        return context;
    }

    private static string[] Names(IRenderedComponent<BzsDataGrid<Row>> grid) =>
        grid.FindAll("tbody td[headers], tbody td").Where(cell => cell.TextContent.Any(char.IsLetter))
            .Select(cell => cell.TextContent.Trim()).ToArray();

    private static RenderFragment Columns => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, "Key", "name");
        builder.AddComponentParameter(2, "Title", "Name");
        builder.AddComponentParameter(3, "ValueSelector", (Func<Row, object?>)(row => row.Name));
        builder.CloseComponent();
        builder.OpenComponent<BzsDataGridColumn<Row>>(4);
        builder.AddComponentParameter(5, "Key", "amount");
        builder.AddComponentParameter(6, "Title", "Amount");
        builder.AddComponentParameter(7, "ValueSelector", (Func<Row, object?>)(row => row.Amount));
        builder.AddComponentParameter(8, "Aggregate", BzsDataGridAggregate.Sum);
        builder.AddComponentParameter(9, "AggregateValueSelector", (Func<Row, decimal?>)(row => row.Amount));
        builder.CloseComponent();
    };
}
