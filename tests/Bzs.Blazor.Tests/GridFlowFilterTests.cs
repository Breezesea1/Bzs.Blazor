using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowFilterTests
{
    [Fact]
    public void GroupedFiltersAndSearchProduceTheSamePagesLocallyAndThroughAProvider()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        var provider = new StockProvider();
        var query = MakeQuery(2);
        var proposals = new List<BzsGridQuery>();
        var local = Render(context, null, query, proposals);
        var remote = Render(context, provider, query, []);

        remote.WaitForAssertion(() => Assert.Equal(["1"], Keys(remote)));
        Assert.Equal(["1"], Keys(local));
        Assert.Equal("2", ActivePage(local));
        Assert.Equal("2", ActivePage(remote));

        remote.Render(p => p.Add(g => g.Query, MakeQuery(2)));
        Assert.Single(provider.Requests);

        local.FindAll("button").Single(button => button.TextContent.Trim() == "Clear all").Click();
        var proposed = Assert.Single(proposals);
        Assert.Equal(1, proposed.Page);
        Assert.Null(proposed.FilterGroup);
        Assert.Equal("stock", proposed.SearchText);
        Assert.Equal(["1"], Keys(local));

        local.Render(p => p.Add(g => g.Query, proposed));
        remote.Render(p => p.Add(g => g.Query, proposed));
        remote.WaitForAssertion(() => Assert.Equal(["5"], Keys(remote)));
        Assert.Equal(["5"], Keys(local));
        Assert.Equal("1", ActivePage(local));
        Assert.Equal("1", ActivePage(remote));
        Assert.Equal(2, provider.Requests.Count);

        local.Render(p => p.Add(g => g.Query, MakeQuery(1)));
        remote.Render(p => p.Add(g => g.Query, MakeQuery(1)));
        remote.WaitForAssertion(() => Assert.Equal(["4"], Keys(remote)));
        Assert.Equal(["4"], Keys(local));

        var empty = new BzsGridQuery(searchText: "unavailable", filterGroup: query.FilterGroup);
        local.Render(p => p.Add(g => g.Query, empty));
        remote.Render(p => p.Add(g => g.Query, empty));
        remote.WaitForAssertion(() => Assert.Contains("No data", remote.Markup));
        Assert.Contains("No data", local.Markup);
    }

    private static BzsGridQuery MakeQuery(int page) => new(
        page: page, pageSize: 1, searchText: "stock",
        sorts: [new("id", BzsDataGridSortDirection.Descending)],
        filterGroup: new(BzsGridFilterJoin.Any,
        [
            new BzsGridFilterGroup(BzsGridFilterJoin.All,
            [
                new BzsDataGridNumberFilter("score", 2, BzsDataGridComparisonOperator.GreaterThan),
                new BzsDataGridBooleanFilter("active", true),
            ]),
            new BzsDataGridTextFilter("note", BzsDataGridTextOperator.IsEmpty),
        ]));

    private static IRenderedComponent<BzsDataGrid<Stock>> Render(
        BunitContext context, StockProvider? provider, BzsGridQuery query, List<BzsGridQuery> proposals) =>
        context.Render<BzsDataGrid<Stock>>(p => p
            .Add(g => g.Items, provider is null ? StockRows : null)
            .Add(g => g.Provider, provider)
            .Add(g => g.Query, query)
            .Add(g => g.QueryChanged, proposals.Add)
            .Add(g => g.ShowSearch, true)
            .Add(g => g.ChildContent, Columns));

    private static readonly Stock[] StockRows =
    [
        new(1, "First stock", 5, true, null),
        new(2, "Second stock", null, true, null),
        new(3, "Third", 5, true, ""),
        new(4, "Fourth stock", null, false, ""),
        new(5, "Fifth stock", 8, false, null),
    ];

    private static RenderFragment Columns => builder =>
    {
        Column(builder, 0, "id", row => row.Id, sortable: true);
        Column(builder, 10, "name", row => row.Name);
        Column(builder, 20, "score", row => row.Score, BzsDataGridFilterKind.Number);
        Column(builder, 30, "active", row => row.Active, BzsDataGridFilterKind.Boolean);
        Column(builder, 40, "note", row => row.Note, BzsDataGridFilterKind.Text);
    };

    private static void Column(RenderTreeBuilder builder, int seq, string key,
        Func<Stock, object?> value, BzsDataGridFilterKind kind = BzsDataGridFilterKind.None, bool sortable = false)
    {
        builder.OpenRegion(seq);
        builder.OpenComponent<BzsDataGridColumn<Stock>>(0);
        builder.AddComponentParameter(1, "Key", key);
        builder.AddComponentParameter(2, "Title", key);
        builder.AddComponentParameter(3, "ValueSelector", value);
        builder.AddComponentParameter(4, "FilterKind", kind);
        builder.AddComponentParameter(5, "Sortable", sortable);
        builder.CloseComponent();
        builder.CloseRegion();
    }

    private static string[] Keys(IRenderedComponent<BzsDataGrid<Stock>> grid) =>
        grid.FindAll("tbody tr").Where(row => row.Children.Length == 5)
            .Select(row => row.Children[0].TextContent.Trim()).ToArray();

    private static string ActivePage(IRenderedComponent<BzsDataGrid<Stock>> grid) =>
        grid.Find("button[aria-current='page']").TextContent.Trim();

    private sealed record Stock(int Id, string Name, decimal? Score, bool Active, string? Note)
    {
        public object? Value(string key) => key switch
        {
            "score" => Score,
            "active" => Active,
            "note" => Note,
            _ => throw new ArgumentOutOfRangeException(nameof(key)),
        };
    }

    private sealed class StockProvider : IBzsDataGridProvider<Stock>
    {
        public List<BzsDataGridRequest> Requests { get; } = [];

        public ValueTask<BzsDataGridResult<Stock>> GetItemsAsync(
            BzsDataGridRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            var matches = StockRows
                .Where(row => request.FilterGroup?.Matches(row.Value) != false)
                .Where(row => request.SearchText is null || row.Name.Contains(request.SearchText, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(row => row.Id)
                .ToArray();
            return ValueTask.FromResult(new BzsDataGridResult<Stock>(
                matches.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToArray(), matches.Length));
        }
    }
}
