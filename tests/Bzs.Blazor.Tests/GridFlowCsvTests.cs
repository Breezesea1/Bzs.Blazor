using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualBasic.FileIO;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowCsvTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CsvUsesTheAcceptedScopeAndLayoutWithoutDownloadingPartialResults(bool remote)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new CsvProvider();
        var query = new BzsGridQuery(page: 2, pageSize: 1, searchText: "ready",
            sorts: [new BzsDataGridSort("id", BzsDataGridSortDirection.Descending)]);
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, remote ? null : Rows)
            .Add(g => g.Provider, remote ? provider : null)
            .Add(g => g.Query, query)
            .Add(g => g.Layout, new BzsGridLayout([new("note", visible: false)], ["item", "id", "note"]))
            .Add(g => g.ShowCsvExport, true)
            .Add(g => g.ChildContent, Columns));
        grid.WaitForAssertion(() => Assert.Contains("quote", grid.Find("tbody").TextContent));

        Assert.Contains("Current page", grid.Markup);
        Assert.Contains("Visible columns", grid.Markup);
        var current = Read(await grid.InvokeAsync(() => grid.Instance.ExportCsvAsync(BzsDataGridCsvScope.CurrentView)));
        Assert.Equal(new[] { "Item", "ID" }, current[0]);
        Assert.Equal(new[] { "comma, quote \"here\"\n第二行", "1" }, current[1]);

        var full = Read(await grid.InvokeAsync(() => grid.Instance.ExportCsvAsync(BzsDataGridCsvScope.FullQuery)));
        Assert.Equal(new[] { "Item", "ID" }, full[0]);
        Assert.Equal(new[] { "'=1+1", "4" }, full[1]);
        Assert.Equal(new[] { "comma, quote \"here\"\n第二行", "1" }, full[2]);
        grid.Render(p => p.Add(g => g.Layout, new BzsGridLayout(columns: [new("note", visible: true)],
            columnOrder: ["id", "item", "note"])));
        var showEmpty = Read(await grid.InvokeAsync(() => grid.Instance.ExportCsvAsync(BzsDataGridCsvScope.FullQuery)));
        Assert.Equal(new[] { "4", "'=1+1", "" }, showEmpty[1]);

        if (remote)
        {
            provider.Fail = true;
            await Assert.ThrowsAsync<IOException>(() => grid.InvokeAsync(
                () => grid.Instance.ExportCsvAsync(BzsDataGridCsvScope.FullQuery)));
            Assert.Contains("quote", grid.Find("tbody").TextContent);
            Assert.Single(provider.PageRequests);
            provider.Fail = false;
        }

        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(searchText: "nothing")));
        grid.WaitForAssertion(() => Assert.Contains("No data", grid.Find("tbody").TextContent));
        var empty = Read(await grid.InvokeAsync(() => grid.Instance.ExportCsvAsync(BzsDataGridCsvScope.FullQuery)));
        Assert.Equal(new[] { "ID", "Item", "Note" }, Assert.Single(empty));
    }

    private static List<string[]> Read(string csv)
    {
        using var parser = new TextFieldParser(new StringReader(csv));
        parser.Delimiters = [","];
        parser.HasFieldsEnclosedInQuotes = true;
        parser.TrimWhiteSpace = false;
        var rows = new List<string[]>();
        while (!parser.EndOfData)
        {
            rows.Add(parser.ReadFields()!);
        }
        return rows;
    }

    private static readonly Row[] Rows =
    [
        new(1, "comma, quote \"here\"\n第二行", "ready"),
        new(2, "Other", "pending"),
        new(4, "=1+1", null),
    ];

    private static readonly RenderFragment Columns = builder =>
    {
        builder.AddContent(0, Column("id", "ID", static row => row.Id, sortable: true,
            search: static row => row.Id == 4 ? "ready" : null));
        builder.AddContent(1, Column("item", "Item", static row => row.Item));
        builder.AddContent(2, Column("note", "Note", static row => row.Note));
    };

    private static RenderFragment Column(string key, string title, Func<Row, object?> selector,
        bool sortable = false, Func<Row, string?>? search = null) => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, "Key", key);
        builder.AddComponentParameter(2, "Title", title);
        builder.AddComponentParameter(3, "ValueSelector", selector);
        builder.AddComponentParameter(4, "Sortable", sortable);
        builder.AddComponentParameter(5, "SearchTextSelector", search);
        builder.CloseComponent();
    };

    private sealed record Row(int Id, string Item, string? Note);

    private sealed class CsvProvider : IBzsDataGridProvider<Row>, IBzsDataGridExportProvider<Row>
    {
        public List<BzsDataGridRequest> PageRequests { get; } = [];
        public bool Fail { get; set; }

        public ValueTask<BzsDataGridResult<Row>> GetItemsAsync(BzsDataGridRequest request, CancellationToken cancellationToken)
        {
            PageRequests.Add(request);
            var rows = Query(request).ToArray();
            return ValueTask.FromResult(new BzsDataGridResult<Row>(
                rows.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToArray(), rows.Length));
        }

        public async IAsyncEnumerable<Row> GetExportRowsAsync(BzsDataGridRequest query,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            foreach (var row in Query(query))
            {
                cancellationToken.ThrowIfCancellationRequested();
                await Task.Yield();
                yield return row;
                if (Fail)
                {
                    throw new IOException("Export failed after one row.");
                }
            }
        }

        private static IEnumerable<Row> Query(BzsDataGridRequest request)
        {
            var rows = Rows.Where(row => request.SearchText is null
                || (row.Note ?? "ready").Contains(request.SearchText, StringComparison.Ordinal));
            return request.Sorts.Count == 0 ? rows : rows.OrderByDescending(row => row.Id);
        }
    }
}
