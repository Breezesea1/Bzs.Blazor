using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace Bzs.Blazor.Tests;

public sealed class GridFlowRangeTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReverseRangeKeepsAcceptedKeysOnFailureAndCanBeRetried(bool remote)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new RangeProvider { FailRange = remote };
        var proposals = new List<BzsGridSelection<Row>>();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Items, remote ? null : MakeRows())
            .Add(g => g.Provider, remote ? provider : null)
            .Add(g => g.Query, new BzsGridQuery(2, 3))
            .Add(g => g.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, [new(8)]))
            .Add(g => g.RangeSelection, true)
            .Add(g => g.ShowSelectAll, true)
            .Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.RowAccessibleName, row => $"Record {row.Id}")
            .Add(g => g.SelectionChanged, proposals.Add)
            .Add(g => g.ChildContent, Column));

        grid.WaitForAssertion(() => Assert.Contains("Record 5", grid.Markup));
        await Checkbox(grid, 5).ClickAsync(new MouseEventArgs());
        Accept(grid, proposals);
        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(1, 3)));
        grid.WaitForAssertion(() => Assert.Contains("Record 2", grid.Markup));

        await Checkbox(grid, 2).ClickAsync(new MouseEventArgs { ShiftKey = true });
        if (remote)
        {
            Assert.Empty(proposals);
            Assert.Contains("Selection range could not be loaded", grid.Find("[role='alert']").TextContent);
            provider.FailRange = false;
            await grid.FindAll("button").Single(button => button.TextContent.Trim() == "Retry range").ClickAsync(new MouseEventArgs());
        }

        Assert.Equal([8, 5, 2, 3, 4], Assert.Single(proposals).Items.Select(row => row.Id));
        Assert.False(Checkbox(grid, 2).HasAttribute("checked"));
        Accept(grid, proposals);
        Assert.True(Checkbox(grid, 2).HasAttribute("checked"));

        if (remote)
        {
            await grid.InvokeAsync(grid.Instance.RefreshAsync);
            Assert.True(Checkbox(grid, 2).HasAttribute("checked"));
        }
        var pageSelection = grid.Find("thead input[type='checkbox']");
        pageSelection.Change(true);
        Assert.Equal([8, 5, 2, 3, 4, 1], Assert.Single(proposals).Items.Select(row => row.Id));
        Accept(grid, proposals);
        pageSelection.Change(false);
        Assert.Equal([8, 5, 4], Assert.Single(proposals).Items.Select(row => row.Id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RefreshSupersedesPendingRangeWithTheSameCriteria(bool rangeFails)
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var pendingRange = new TaskCompletionSource<IReadOnlyList<Row>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var provider = new RangeProvider { PendingRange = pendingRange };
        var proposals = new List<BzsGridSelection<Row>>();
        var failures = new List<Exception>();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Provider, provider)
            .Add(g => g.Query, new BzsGridQuery(1, 3))
            .Add(g => g.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, [new(8)]))
            .Add(g => g.RangeSelection, true)
            .Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.RowAccessibleName, row => $"Record {row.Id}")
            .Add(g => g.SelectionChanged, proposals.Add)
            .Add(g => g.RangeSelectionFailed, failures.Add)
            .Add(g => g.ChildContent, Column));

        grid.WaitForAssertion(() => Assert.Contains("Record 2", grid.Markup));
        await Checkbox(grid, 1).ClickAsync(new MouseEventArgs());
        Accept(grid, proposals);
        var shiftClick = new MouseEventArgs { ShiftKey = true };
        var oldRange = Checkbox(grid, 3).ClickAsync(shiftClick);
        grid.WaitForAssertion(() => Assert.Contains("Selecting rows", grid.Markup));
        var cancellation = provider.RangeCancellation;

        var refreshedPage = new TaskCompletionSource<BzsDataGridResult<Row>>(TaskCreationOptions.RunContinuationsAsynchronously);
        provider.Pending = refreshedPage;
        var refresh = grid.Instance.RefreshAsync();
        grid.WaitForAssertion(() => Assert.Equal("true", grid.Find("table").GetAttribute("aria-busy")));
        Assert.True(cancellation.IsCancellationRequested);
        Assert.DoesNotContain("Selecting rows", grid.Markup);
        var rangeDuringRefresh = Checkbox(grid, 3).ClickAsync(shiftClick);

        var refreshedAnchor = new Row(1);
        var refreshedTarget = new Row(3);
        provider.Rows = [refreshedAnchor, refreshedTarget, .. provider.Rows.Skip(3)];
        refreshedPage.SetResult(new BzsDataGridResult<Row>(provider.Rows.Take(3).ToArray(), provider.Rows.Length));
        await refresh;
        grid.WaitForAssertion(() => Assert.DoesNotContain("Record 2", grid.Markup));

        if (rangeFails)
        {
            pendingRange.SetException(new InvalidOperationException("Stale range failure."));
        }
        else
        {
            pendingRange.SetResult([new(1), new(2), new(3)]);
        }
        await Task.WhenAll(oldRange, rangeDuringRefresh);

        Assert.Equal(1, provider.RangeCount);
        Assert.Empty(failures);
        Assert.Empty(proposals);
        Assert.Empty(grid.FindAll("[role='alert']"));
        Assert.True(Checkbox(grid, 1).HasAttribute("checked"));

        provider.PendingRange = null;
        await Checkbox(grid, 3).ClickAsync(shiftClick);
        var selected = Assert.Single(proposals).Items;
        Assert.Equal([8, 1, 3], selected.Select(row => row.Id));
        Assert.Same(refreshedAnchor, selected[1]);
        Assert.Same(refreshedTarget, selected[2]);
    }

    [Fact]
    public async Task AClickOnRetainedRowsCannotSetAnAnchorForTheNewQuery()
    {
        using var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var provider = new RangeProvider();
        var proposals = new List<BzsGridSelection<Row>>();
        var grid = context.Render<BzsDataGrid<Row>>(p => p
            .Add(g => g.Provider, provider)
            .Add(g => g.Query, new BzsGridQuery(1, 3))
            .Add(g => g.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple))
            .Add(g => g.RangeSelection, true)
            .Add(g => g.ItemKey, row => row.Id)
            .Add(g => g.RowAccessibleName, row => $"Record {row.Id}")
            .Add(g => g.SelectionChanged, proposals.Add)
            .Add(g => g.ChildContent, Column));

        grid.WaitForAssertion(() => Assert.Contains("Record 2", grid.Markup));
        provider.Pending = new(TaskCreationOptions.RunContinuationsAsynchronously);
        grid.Render(p => p.Add(g => g.Query, new BzsGridQuery(1, 3, searchText: "7")));
        await Checkbox(grid, 2).ClickAsync(new MouseEventArgs());
        Accept(grid, proposals);
        provider.Pending.SetResult(new BzsDataGridResult<Row>([new(7)], 1));
        grid.WaitForAssertion(() => Assert.Contains("Record 7", grid.Markup));
        await Checkbox(grid, 7).ClickAsync(new MouseEventArgs { ShiftKey = true });

        Assert.Equal(0, provider.RangeCount);
        Assert.Equal([2, 7], Assert.Single(proposals).Items.Select(row => row.Id));
    }

    private static AngleSharp.Dom.IElement Checkbox(IRenderedComponent<BzsDataGrid<Row>> grid, int id) =>
        grid.FindAll("tbody input[type='checkbox']").Single(input =>
            input.GetAttribute("aria-label")!.EndsWith($"Record {id}", StringComparison.Ordinal));

    private static void Accept(IRenderedComponent<BzsDataGrid<Row>> grid, List<BzsGridSelection<Row>> proposals)
    {
        var proposal = Assert.Single(proposals);
        proposals.Clear();
        grid.Render(p => p.Add(g => g.Selection, proposal));
    }

    private static readonly RenderFragment Column = builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddComponentParameter(1, "Key", "id");
        builder.AddComponentParameter(2, "Title", "ID");
        builder.AddComponentParameter(3, "ValueSelector", (Func<Row, object?>)(row => row.Id));
        builder.CloseComponent();
    };

    private static Row[] MakeRows() => Enumerable.Range(1, 8).Select(id => new Row(id)).ToArray();

    private sealed record Row(int Id);

    private sealed class RangeProvider : IBzsDataGridProvider<Row>, IBzsDataGridRangeProvider<Row>
    {
        public Row[] Rows { get; set; } = MakeRows();
        public bool FailRange { get; set; }
        public int RangeCount { get; private set; }
        public CancellationToken RangeCancellation { get; private set; }
        public TaskCompletionSource<BzsDataGridResult<Row>>? Pending { get; set; }
        public TaskCompletionSource<IReadOnlyList<Row>>? PendingRange { get; set; }

        public ValueTask<BzsDataGridResult<Row>> GetItemsAsync(
            BzsDataGridRequest request, CancellationToken cancellationToken) =>
            Pending is not null ? new(Pending.Task) : ValueTask.FromResult(new BzsDataGridResult<Row>(
                Rows.Skip((request.Page - 1) * request.PageSize).Take(request.PageSize).ToArray(), Rows.Length));

        public ValueTask<IReadOnlyList<Row>> GetRangeAsync(
            BzsDataGridRangeRequest request, CancellationToken cancellationToken)
        {
            RangeCount++;
            RangeCancellation = cancellationToken;
            if (PendingRange is not null)
            {
                return new(PendingRange.Task);
            }

            if (FailRange)
            {
                throw new InvalidOperationException("Range unavailable.");
            }
            var start = Math.Min((int)request.AnchorKey, (int)request.TargetKey);
            var end = Math.Max((int)request.AnchorKey, (int)request.TargetKey);
            return ValueTask.FromResult<IReadOnlyList<Row>>(Rows.Where(row => row.Id >= start && row.Id <= end).ToArray());
        }
    }
}
