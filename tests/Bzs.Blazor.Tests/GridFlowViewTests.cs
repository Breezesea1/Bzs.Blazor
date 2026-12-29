using System.Text.Json;
using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowViewTests
{
    [Fact]
    public void RestoredLayoutDoesNotReloadTheDisplayedQueryAndQueryCanResumeSeparately()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new Provider();
        var query = new BzsGridQuery(page: 2, pageSize: 1, searchText: "stock",
            filters: [new BzsDataGridTextFilter("name", "New", BzsDataGridTextOperator.StartsWith)],
            sorts: [new BzsDataGridSort("name", BzsDataGridSortDirection.Descending)],
            filterGroup: new(BzsGridFilterJoin.All, [new BzsDataGridTextFilter("name", " stock", BzsDataGridTextOperator.EndsWith)]));
        var savedLayout = new BzsGridLayout(
            [new("quantity", 140, true, BzsDataGridColumnSticky.Start), new("removed", 72, false)],
            ["removed", "quantity", "name"]);
        var restoredLayout = BzsGridViewSerializer.DeserializeLayout(BzsGridViewSerializer.SerializeLayout(savedLayout));
        var restoredQuery = BzsGridViewSerializer.DeserializeQuery(BzsGridViewSerializer.SerializeQuery(query));
        var grid = context.Render<BzsDataGrid<string>>(p => p
            .Add(g => g.Provider, provider)
            .Add(g => g.Query, query)
            .Add(g => g.ItemKey, row => row)
            .Add(g => g.Selection, new BzsGridSelection<string>(BzsDataGridSelectionMode.Multiple, ["New stock"]))
            .Add(g => g.ChildContent, Columns));

        grid.WaitForAssertion(() => Assert.Single(provider.Requests));
        grid.Render(p => p.Add(g => g.Layout, restoredLayout));
        Assert.Equal(["Quantity", "Name", "New"], Headers(grid));
        Assert.Equal(140, restoredLayout.Columns[0].Width);
        Assert.Equal(true, restoredLayout.Columns[0].Visible);
        Assert.Equal(BzsDataGridColumnSticky.Start, restoredLayout.Columns[0].Sticky);
        Assert.True(grid.Find("tbody input[type='checkbox']").HasAttribute("checked"));
        Assert.Single(provider.Requests);

        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery()));
        grid.WaitForAssertion(() => Assert.Equal(2, provider.Requests.Count));
        grid.Render(p => p.Add(g => g.Query, restoredQuery));
        grid.WaitForAssertion(() => Assert.Equal(3, provider.Requests.Count));
        var resumed = provider.Requests[^1];
        Assert.Equal(2, resumed.Page);
        Assert.Equal(1, resumed.PageSize);
        Assert.Equal("stock", resumed.SearchText);
        Assert.Equal(BzsDataGridSortDirection.Descending, Assert.Single(resumed.Sorts).Direction);
        Assert.Equal("New", Assert.IsType<BzsDataGridTextFilter>(Assert.Single(resumed.Filters)).Value);
        Assert.True(resumed.FilterGroup!.Matches(_ => "New stock"));
        Assert.False(resumed.FilterGroup!.Matches(_ => "stock room"));
        Assert.Equal(["Quantity", "Name", "New"], Headers(grid));
    }

    [Theory]
    [InlineData("{\"version\":2,\"layout\":{}}")]
    [InlineData("{\"version\":1,\"layout\":{\"columns\":[{\"columnKey\":\"name\",\"width\":-12}]}}")]
    [InlineData("{\"version\":1,\"layout\":{\"columnOrder\":[\"name\",\"name\"]}}")]
    [InlineData("{\"version\":1,\"layout\":")]
    [InlineData("{\"version\":1,\"query\":{}}")]
    public void InvalidLayoutDocumentsAreRejected(string json) =>
        Assert.Throws<JsonException>(() => BzsGridViewSerializer.DeserializeLayout(json));

    private static string[] Headers(IRenderedComponent<BzsDataGrid<string>> grid) =>
        grid.FindAll("thead th").Skip(1).Select(th => th.TextContent.Trim()).ToArray();

    private static readonly RenderFragment Columns = builder =>
    {
        builder.AddContent(0, Column("name", "Name"));
        builder.AddContent(1, Column("quantity", "Quantity"));
        builder.AddContent(2, Column("new", "New"));
    };

    private static RenderFragment Column(string key, string title) => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<string>>(0);
        builder.AddComponentParameter(1, "Key", key);
        builder.AddComponentParameter(2, "Title", title);
        builder.AddComponentParameter(3, "ValueSelector", (Func<string, object?>)(row => row));
        builder.AddComponentParameter(4, "Sortable", true);
        builder.AddComponentParameter(5, "FilterKind", BzsDataGridFilterKind.Text);
        builder.CloseComponent();
    };

    private sealed class Provider : IBzsDataGridProvider<string>
    {
        public List<BzsDataGridRequest> Requests { get; } = [];

        public ValueTask<BzsDataGridResult<string>> GetItemsAsync(
            BzsDataGridRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return ValueTask.FromResult(new BzsDataGridResult<string>(["New stock"], 4));
        }
    }
}
