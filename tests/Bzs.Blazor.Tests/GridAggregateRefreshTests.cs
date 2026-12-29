using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridAggregateRefreshTests
{
    private sealed record Row(string Area, decimal Amount);

    private static readonly Func<Row, object?> Amount = static row => row.Amount;
    private static readonly Func<Row, decimal?> AggregateAmount = static row => row.Amount;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ChangingOnlyTheAggregateUpdatesGroupAndGridTotals(bool useProvider)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));

        Row[] items = [new("North", 10), new("North", 20), new("South", 30)];
        var provider = new RowProvider(items);
        var searchReads = 0;
        Func<Row, string?> searchText = row =>
        {
            searchReads++;
            return row.Area;
        };
        var grid = context.Render<BzsDataGrid<Row>>(parameters =>
        {
            parameters
                .Add(g => g.Grouping, new BzsDataGridGrouping<Row>(static row => row.Area))
                .Add(g => g.ChildContent, Columns(BzsDataGridAggregate.Sum, searchText));
            if (useProvider)
            {
                parameters.Add(g => g.Provider, provider);
            }
            else
            {
                parameters.Add(g => g.Items, items).Add(g => g.Query, new BzsGridQuery(searchText: "th"));
            }
        });

        grid.WaitForAssertion(() => Assert.Equal("30", grid.Find("th[scope=row] dd").TextContent.Trim()));
        Assert.Equal("60", grid.Find("tfoot td").TextContent.Trim());

        searchReads = 0;
        grid.Render(parameters => parameters.Add(g => g.ChildContent, Columns(BzsDataGridAggregate.Average, searchText)));

        Assert.Equal("15", grid.Find("th[scope=row] dd").TextContent.Trim());
        Assert.Equal("20", grid.Find("tfoot td").TextContent.Trim());
        Assert.Equal(useProvider ? 1 : 0, provider.RequestCount);
        Assert.InRange(searchReads, 0, items.Length);
    }

    [Fact]
    public void CapturedAggregateSelectorsSettleAndRefreshWithoutProviderWork()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new RowProvider([new("North", 15)]);
        var compositions = 0;
        RenderFragment Captured(decimal factor) => builder =>
        {
            Assert.InRange(++compositions, 1, 6);
            foreach (var multiplier in new[] { factor })
            {
                builder.OpenComponent<BzsDataGridColumn<Row>>(0);
                builder.AddComponentParameter(1, nameof(BzsDataGridColumn<Row>.Key), "adjusted");
                builder.AddComponentParameter(2, nameof(BzsDataGridColumn<Row>.Title), "Adjusted");
                builder.AddComponentParameter(3, nameof(BzsDataGridColumn<Row>.ValueSelector), Amount);
                builder.AddComponentParameter(4, nameof(BzsDataGridColumn<Row>.Aggregate), BzsDataGridAggregate.Sum);
                builder.AddComponentParameter(5, nameof(BzsDataGridColumn<Row>.AggregateValueSelector),
                    (Func<Row, decimal?>)(row => row.Amount * multiplier));
                builder.CloseComponent();
            }
        };

        var grid = context.Render<BzsDataGrid<Row>>(p => p.Add(g => g.Provider, provider)
            .Add(g => g.ChildContent, Captured(2)));
        grid.WaitForAssertion(() => Assert.Equal("30", grid.Find("tfoot td").TextContent.Trim()));
        grid.Render(p => p.Add(g => g.ChildContent, Captured(3)));
        Assert.Equal("45", grid.Find("tfoot td").TextContent.Trim());
        Assert.Equal(1, provider.RequestCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChangingOnlyACommandTemplateRefreshesAvailability(bool edit)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new RowProvider([new("North", 15)]);
        RenderFragment<Row> cell = static row => builder => builder.AddContent(0, row.Area);
        RenderFragment<BzsDataGridEditorContext<Row>> editor = static _ => builder => builder.AddContent(0, "Draft");
        Func<Row, string?> text = static row => row.Area;
        RenderFragment Fields(bool enabled) => builder =>
        {
            builder.OpenComponent<BzsDataGridColumn<Row>>(0);
            builder.AddComponentParameter(1, nameof(BzsDataGridColumn<Row>.Key), "area");
            builder.AddComponentParameter(2, nameof(BzsDataGridColumn<Row>.Title), "Area");
            builder.AddComponentParameter(3, nameof(BzsDataGridColumn<Row>.CellTemplate), cell);
            builder.AddComponentParameter(4, nameof(BzsDataGridColumn<Row>.EditorTemplate), edit && enabled ? editor : null);
            builder.AddComponentParameter(5, nameof(BzsDataGridColumn<Row>.ExportTextSelector), !edit && enabled ? text : null);
            builder.CloseComponent();
        };

        var grid = context.Render<BzsDataGrid<Row>>(p => p.Add(g => g.Provider, provider)
            .Add(g => g.ItemKey, row => row.Area)
            .Add(g => g.ShowCsvExport, true)
            .Add(g => g.Editing, new BzsDataGridEditing<Row> { SaveAsync = static (_, _) => Task.FromResult(new BzsDataGridEditResult()) })
            .Add(g => g.ChildContent, Fields(false)));
        grid.WaitForAssertion(() => Assert.Contains("North", grid.Markup));
        bool Enabled() => edit
            ? grid.FindAll("button").Any(b => b.TextContent.Trim() == "Edit")
            : !grid.FindAll("button").Single(b => b.TextContent.Contains("CSV")).HasAttribute("disabled");
        Assert.False(Enabled());
        grid.Render(p => p.Add(g => g.ChildContent, Fields(true)));
        Assert.True(Enabled());
        grid.Render(p => p.Add(g => g.ChildContent, Fields(false)));
        Assert.False(Enabled());
        Assert.Equal(1, provider.RequestCount);
    }

    [Fact]
    public void ReapplyingRestoredChoicesKeepsTheExactValuesAndDoesNotProposeANewQuery()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        string[] values = ["North, East", "South"];
        var proposals = new List<BzsGridQuery>();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, [new("North, East", 15), new("South", 10)])
            .Add(g => g.Query, new BzsGridQuery(filters: [new BzsDataGridChoiceFilter("area", values)]))
            .Add(g => g.QueryChanged, proposals.Add)
            .Add(g => g.ChildContent, builder =>
            {
                builder.OpenComponent<BzsDataGridColumn<Row>>(0);
                builder.AddComponentParameter(1, "Key", "area");
                builder.AddComponentParameter(2, "Title", "Area");
                builder.AddComponentParameter(3, "ValueSelector", (Func<Row, object?>)(row => row.Area));
                builder.AddComponentParameter(4, "FilterKind", BzsDataGridFilterKind.Choice);
                builder.AddComponentParameter(5, "FilterChoices", values);
                builder.CloseComponent();
            }));

        Assert.Contains("North, East, South", grid.Markup);
        grid.Find("th button[aria-expanded]").Click();
        Assert.Equal(2, grid.FindAll("input[type=checkbox][checked]").Count);
        grid.FindAll("button").Single(b => b.TextContent.Trim().StartsWith("Apply", StringComparison.Ordinal)).Click();
        Assert.Empty(proposals);
    }

    private static RenderFragment Columns(BzsDataGridAggregate aggregate, Func<Row, string?> searchText) => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, nameof(BzsDataGridColumn<Row>.Key), "amount");
        builder.AddComponentParameter(2, nameof(BzsDataGridColumn<Row>.Title), "Amount");
        builder.AddComponentParameter(3, nameof(BzsDataGridColumn<Row>.ValueSelector), Amount);
        builder.AddComponentParameter(4, nameof(BzsDataGridColumn<Row>.Format), "0.##");
        builder.AddComponentParameter(5, nameof(BzsDataGridColumn<Row>.Aggregate), aggregate);
        builder.AddComponentParameter(6, nameof(BzsDataGridColumn<Row>.AggregateValueSelector), AggregateAmount);
        builder.AddComponentParameter(7, nameof(BzsDataGridColumn<Row>.SearchTextSelector), searchText);
        builder.CloseComponent();
    };

    private sealed class RowProvider(IReadOnlyList<Row> items) : IBzsDataGridProvider<Row>
    {
        internal int RequestCount { get; private set; }

        public ValueTask<BzsDataGridResult<Row>> GetItemsAsync(BzsDataGridRequest request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return ValueTask.FromResult(new BzsDataGridResult<Row>(items, totalCount: items.Count));
        }
    }
}
