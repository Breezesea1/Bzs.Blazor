using System.Collections.Concurrent;
using System.Globalization;
using Bunit;
using Bunit.JSInterop;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Bzs.Blazor.Tests;

public sealed class DataGridServerTests
{
    [Theory]
    [InlineData(true, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(false, false, false)]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, true)]
    public void ProviderFooterControlsDoNotChangePagingRequests(
        bool showPageSizeSelector,
        bool showPagination,
        bool hasKnownTotal)
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request =>
            hasKnownTotal
                ? new BzsDataGridResult<Row>([new(request.Page, "Current")], totalCount: 50)
                : new BzsDataGridResult<Row>([new(request.Page, "Current")], hasNextPage: true));
        var cut = RenderProviderGrid(
            context,
            provider,
            query: new BzsGridQuery(page: 2, pageSize: 25),
            configure: parameters =>
            {
                parameters.Add(component => component.ShowPageSizeSelector, showPageSizeSelector);
                parameters.Add(component => component.ShowPagination, showPagination);
            });

        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        Assert.Equal(2, provider.Calls.Single().Page);
        Assert.Equal(25, provider.Calls.Single().PageSize);
        Assert.Equal(showPageSizeSelector, cut.FindAll("[aria-label='Rows per page']").Count == 1);
        Assert.Equal(showPagination, cut.FindAll("[aria-label='Data pages']").Count == 1);
    }

    [Fact]
    public void ProviderRequestLoadsAcceptedKnownTotalRows()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(11, "Ada")], totalCount: 25));

        var cut = RenderProviderGrid(
            context,
            provider,
            page: 2,
            filters: [new BzsDataGridTextFilter("name", "Ad")]);

        cut.WaitForAssertion(() => Assert.Equal("Ada", cut.Find("tbody td").TextContent.Trim()));
        var request = Assert.Single(provider.Calls);
        Assert.Equal(2, request.Page);
        Assert.Equal(10, request.PageSize);
        Assert.IsType<BzsDataGridTextFilter>(Assert.Single(request.Filters));
        Assert.Equal("2", cut.Find("button[aria-current='page']").TextContent.Trim());
    }

    [Fact]
    public void StructurallyEqualControlledStateDoesNotReload()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(1, "Ada")], false));
        var cut = RenderProviderGrid(
            context,
            provider,
            filters: [new BzsDataGridTextFilter("name", "Ada")]);
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));

        cut.Render(parameters => parameters.Add(
            component => component.Query,
            new BzsGridQuery(filters: [new BzsDataGridTextFilter("name", "Ada")])));

        Assert.Single(provider.Calls);
    }

    [Fact]
    public async Task RefreshAsyncReloadsTheCurrentProviderRequest()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(request.Page, "Current")], false));
        var sort = new BzsDataGridSort("name", BzsDataGridSortDirection.Descending);
        var filters = new BzsDataGridFilter[] { new BzsDataGridTextFilter("name", "Ada") };
        var cut = RenderProviderGrid(
            context,
            provider,
            query: new BzsGridQuery(page: 2, filters: filters, sorts: [sort]));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));

        await cut.Instance.RefreshAsync();

        Assert.Equal(2, provider.Calls.Count);
        var refresh = provider.Calls.Last();
        Assert.Equal(2, refresh.Page);
        Assert.Equal(10, refresh.PageSize);
        Assert.Equal(sort, refresh.Sort);
        Assert.Equal(filters, refresh.Filters);
    }

    [Fact]
    public async Task RefreshAsyncReflectsExternalMutationsWithoutReplacingTheProvider()
    {
        using var context = CreateContext();
        var rows = new List<Row> { new(1, "Initial") };
        var provider = new RecordingProvider(_ => new BzsDataGridResult<Row>(rows.ToArray(), rows.Count));
        var cut = RenderProviderGrid(context, provider);
        cut.WaitForAssertion(() => Assert.Contains("Initial", cut.Markup));

        rows.Add(new Row(2, "Created"));
        await cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Contains("Created", cut.Markup));

        rows[0] = new Row(1, "Updated");
        await cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Contains("Updated", cut.Markup));

        rows.RemoveAt(1);
        await cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.DoesNotContain("Created", cut.Markup));

        Assert.Equal(4, provider.Calls.Count);
    }

    [Fact]
    public async Task RefreshAsyncFailureRetainsAcceptedRowsAndReportsThroughProviderFailed()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var failures = new List<Exception>();
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters => parameters.Add(component => component.ProviderFailed, failures.Add));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Accepted")], false));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        var refresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        Assert.Contains("Accepted", cut.Find("tbody").TextContent);
        provider.Calls.Last().Completion.SetException(new InvalidOperationException("refresh failed"));

        await refresh;
        cut.WaitForAssertion(() => Assert.Single(failures));
        Assert.Contains("Accepted", cut.Find("tbody").TextContent);
    }

    [Fact]
    public async Task RefreshAsyncInvalidResultRetainsAcceptedRowsAndReportsThroughProviderFailed()
    {
        using var context = CreateContext();
        var callCount = 0;
        var provider = new RecordingProvider(_ => ++callCount == 1
            ? new BzsDataGridResult<Row>([new(1, "Accepted")], false)
            : new BzsDataGridResult<Row>(
                Enumerable.Range(1, 11).Select(index => new Row(index, $"Invalid {index}")).ToArray(),
                hasNextPage: false));
        var failures = new List<Exception>();
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters => parameters.Add(component => component.ProviderFailed, failures.Add));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        await cut.Instance.RefreshAsync();

        cut.WaitForAssertion(() => Assert.Single(failures));
        Assert.Contains("Accepted", cut.Find("tbody").TextContent);
    }

    [Fact]
    public async Task ConcurrentRefreshAsyncCallsUseOnlyTheLatestResult()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var cut = RenderProviderGrid(context, provider);
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Accepted")], false));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        var firstRefresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        var firstRefreshCall = provider.Calls.Last();
        var secondRefresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(3, provider.Calls.Count));
        var secondRefreshCall = provider.Calls.Last();

        await firstRefresh;
        Assert.True(firstRefreshCall.CancellationToken.IsCancellationRequested);
        secondRefreshCall.Completion.SetResult(
            new BzsDataGridResult<Row>([new(3, "Current")], false));
        await secondRefresh;
        firstRefreshCall.Completion.SetResult(
            new BzsDataGridResult<Row>([new(2, "Stale")], false));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Current", cut.Find("tbody").TextContent);
            Assert.DoesNotContain("Stale", cut.Find("tbody").TextContent);
        });
    }

    [Fact]
    public async Task ParameterChangeSupersedesRefreshAsyncAndUsesTheNewRequest()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var cut = RenderProviderGrid(context, provider);
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Accepted")], false));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        var refresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        var refreshCall = provider.Calls.Last();
        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(page: 2)));
        cut.WaitForAssertion(() => Assert.Equal(3, provider.Calls.Count));

        await refresh;
        Assert.True(refreshCall.CancellationToken.IsCancellationRequested);
        provider.Calls.Last().Completion.SetResult(
            new BzsDataGridResult<Row>([new(2, "Page two")], false));
        refreshCall.Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Stale")], false));

        cut.WaitForAssertion(() => Assert.Contains("Page two", cut.Find("tbody").TextContent));
    }

    [Fact]
    public async Task ReplacingTheProviderSupersedesRefreshAsync()
    {
        using var context = CreateContext();
        var firstProvider = new ControllableProvider();
        var secondProvider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(request.Page, "Replacement")], false));
        var cut = RenderProviderGrid(context, firstProvider);
        cut.WaitForAssertion(() => Assert.Single(firstProvider.Calls));
        firstProvider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Accepted")], false));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        var refresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(2, firstProvider.Calls.Count));
        var refreshCall = firstProvider.Calls.Last();
        cut.Render(parameters => parameters.Add(component => component.Provider, secondProvider));

        await refresh;
        cut.WaitForAssertion(() => Assert.Contains("Replacement", cut.Find("tbody").TextContent));
        Assert.True(refreshCall.CancellationToken.IsCancellationRequested);
        refreshCall.Completion.SetResult(new BzsDataGridResult<Row>([new(1, "Stale")], false));
        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Replacement", cut.Markup);
            Assert.DoesNotContain("Stale", cut.Markup);
        });
    }

    [Fact]
    public async Task RefreshAsyncFailsFastInItemsMode()
    {
        using var context = CreateContext();
        var cut = context.Render<BzsDataGrid<Row>>(parameters =>
        {
            parameters.Add(component => component.Items, new[] { new Row(1, "Local") });
            parameters.Add(component => component.ChildContent, BuildColumns());
        });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            async () => await cut.Instance.RefreshAsync());

        Assert.Contains("Provider mode", exception.Message);
    }

    [Fact]
    public async Task RefreshAsyncAfterDisposalCompletesWithoutProviderWork()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(request.Page, "Loaded")], false));
        var cut = RenderProviderGrid(context, provider);
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));

        await cut.Instance.DisposeAsync();
        await cut.Instance.RefreshAsync();

        Assert.Single(provider.Calls);
    }

    [Fact]
    public async Task RefreshAsyncBeforeInteractivityQueuesItsCurrentRequest()
    {
        using var context = CreateContext();
        context.Renderer.SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        var provider = new ControllableProvider();
        var cut = RenderProviderGrid(context, provider, page: 2);

        Assert.Empty(provider.Calls);
        var refresh = cut.Instance.RefreshAsync();
        Assert.False(refresh.IsCompleted);

        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(page: 2)));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        Assert.Equal(2, provider.Calls.Single().Request.Page);
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(2, "Interactive")], false));

        await refresh;
        cut.WaitForAssertion(() => Assert.Contains("Interactive", cut.Find("tbody").TextContent));
    }

    [Fact]
    public async Task InteractiveRefreshSupersedesAQueuedStaticRefreshWithoutStartingIt()
    {
        using var context = CreateContext();
        context.Renderer.SetRendererInfo(new RendererInfo("Static", isInteractive: false));
        var provider = new ControllableProvider();
        var cut = RenderProviderGrid(context, provider);
        var queuedRefresh = cut.Instance.RefreshAsync();

        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        var interactiveRefresh = cut.Instance.RefreshAsync();

        await queuedRefresh;
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Interactive refresh")], false));
        await interactiveRefresh;
        cut.WaitForAssertion(() => Assert.Contains("Interactive refresh", cut.Markup));
        Assert.Single(provider.Calls);
    }

    [Fact]
    public async Task RefreshAsyncReconcilesSelectionByKeyWithoutRequestingASelectionChange()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var selected = new Row(1, "Selected before refresh");
        var offPageSelection = new Row(9, "Off page");
        var selectionChanges = new List<IReadOnlyList<Row>>();
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters =>
            {
                parameters.Add(component => component.ItemKey, row => row.Id);
                parameters.Add(component => component.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, new[] { selected, offPageSelection }));
                parameters.Add(component => component.SelectionChanged, value => selectionChanges.Add(value.Items));
            });
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Initial instance")], false));
        cut.WaitForAssertion(() => Assert.True(cut.Find("[aria-label='Select row 1']").HasAttribute("checked")));

        var refresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        var refreshedSelected = new Row(1, "Refreshed instance");
        var refreshedAddition = new Row(2, "Refreshed addition");
        provider.Calls.Last().Completion.SetResult(
            new BzsDataGridResult<Row>([refreshedSelected, refreshedAddition], false));

        await refresh;
        cut.WaitForAssertion(() => Assert.Contains("Refreshed instance", cut.Markup));
        Assert.Empty(selectionChanges);
        Assert.True(cut.Find("[aria-label='Select row 1']").HasAttribute("checked"));

        cut.Find("[aria-label='Select row 2']").Change(true);

        var requested = Assert.Single(selectionChanges);
        Assert.Equal([1, 9, 2], requested.Select(static row => row.Id));
        Assert.Same(refreshedSelected, requested[0]);
        Assert.Same(offPageSelection, requested[1]);
        Assert.Same(refreshedAddition, requested[2]);
    }

    [Fact]
    public async Task CurrentPageSelectAllUsesRefreshedProviderInstancesAndPreservesOffPageSelections()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var selectedBeforeRefresh = new Row(1, "Selected before refresh");
        var offPageSelection = new Row(9, "Off page");
        IReadOnlyList<Row>? requested = null;
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters =>
            {
                parameters.Add(component => component.ShowSelectAll, true);
                parameters.Add(component => component.ItemKey, row => row.Id);
                parameters.Add(component => component.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, new[] { selectedBeforeRefresh, offPageSelection }));
                parameters.Add(component => component.SelectionChanged, value => requested = value.Items);
            });
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Initial instance")], false));
        cut.WaitForAssertion(() => Assert.Equal("true", SelectAll(cut).GetAttribute("aria-checked")));

        var refresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        var refreshedFirst = new Row(1, "Refreshed instance");
        var refreshedSecond = new Row(2, "Refreshed addition");
        provider.Calls.Last().Completion.SetResult(
            new BzsDataGridResult<Row>([refreshedFirst, refreshedSecond], false));
        await refresh;
        cut.WaitForAssertion(() => Assert.Equal("mixed", SelectAll(cut).GetAttribute("aria-checked")));

        SelectAll(cut).Change(true);

        var selection = Assert.IsAssignableFrom<IReadOnlyList<Row>>(requested);
        Assert.Equal([1, 9, 2], selection.Select(static row => row.Id));
        Assert.Same(refreshedFirst, selection[0]);
        Assert.Same(offPageSelection, selection[1]);
        Assert.Same(refreshedSecond, selection[2]);
    }

    [Fact]
    public async Task CurrentPageSelectAllUsesRetainedProviderRowsDuringAndAfterAFailedRefresh()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var selectedBeforeRefresh = new Row(1, "Selected before refresh");
        IReadOnlyList<Row>? requested = null;
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters =>
            {
                parameters.Add(component => component.ShowSelectAll, true);
                parameters.Add(component => component.ItemKey, row => row.Id);
                parameters.Add(component => component.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, new[] { selectedBeforeRefresh }));
                parameters.Add(component => component.SelectionChanged, value => requested = value.Items);
            });
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        var acceptedFirst = new Row(1, "Accepted first");
        var acceptedSecond = new Row(2, "Accepted second");
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([acceptedFirst, acceptedSecond], false));
        cut.WaitForAssertion(() => Assert.Equal("mixed", SelectAll(cut).GetAttribute("aria-checked")));

        var refresh = cut.Instance.RefreshAsync();
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        Assert.Equal("mixed", SelectAll(cut).GetAttribute("aria-checked"));
        provider.Calls.Last().Completion.SetException(new InvalidOperationException("refresh failed"));
        await refresh;
        cut.WaitForAssertion(() => Assert.Equal("mixed", SelectAll(cut).GetAttribute("aria-checked")));

        SelectAll(cut).Change(true);

        var selection = Assert.IsAssignableFrom<IReadOnlyList<Row>>(requested);
        Assert.Equal([1, 2], selection.Select(static row => row.Id));
        Assert.Same(acceptedFirst, selection[0]);
        Assert.Same(acceptedSecond, selection[1]);
    }

    [Fact]
    public void CurrentPageSelectAllIsDisabledForAnAcceptedEmptyProviderPage()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(_ => new BzsDataGridResult<Row>([], hasNextPage: false));
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters =>
            {
                parameters.Add(component => component.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple));
                parameters.Add(component => component.ShowSelectAll, true);
                parameters.Add(component => component.ItemKey, row => row.Id);
            });

        cut.WaitForAssertion(() => Assert.True(SelectAll(cut).HasAttribute("disabled")));
        Assert.Equal("false", SelectAll(cut).GetAttribute("aria-checked"));
    }

    [Fact]
    public void StaleProviderCompletionCannotReplaceTheCurrentPage()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var cut = RenderProviderGrid(context, provider);
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        var first = provider.Calls.First();

        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(page: 2)));
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        var second = provider.Calls.Last();
        second.Completion.SetResult(new BzsDataGridResult<Row>([new(2, "Current")], false));
        cut.WaitForAssertion(() => Assert.Contains("Current", cut.Find("tbody").TextContent));

        first.Completion.SetResult(new BzsDataGridResult<Row>([new(1, "Stale")], true));

        cut.WaitForAssertion(() =>
        {
            Assert.Contains("Current", cut.Find("tbody").TextContent);
            Assert.DoesNotContain("Stale", cut.Find("tbody").TextContent);
            Assert.True(first.CancellationToken.IsCancellationRequested);
        });
    }

    [Fact]
    public void KnownTotalShrinkRequestsCorrectionOnceWithoutRenderingAnInvalidPager()
    {
        using var context = CreateContext();
        var requestedPages = new List<int>();
        var provider = new RecordingProvider(request => new BzsDataGridResult<Row>([], totalCount: 20));

        var cut = RenderProviderGrid(
            context,
            provider,
            page: 5,
            configure: parameters => parameters.Add(component => component.QueryChanged, value => requestedPages.Add(value.Page)));

        cut.WaitForAssertion(() => Assert.Equal([2], requestedPages));
        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(page: 5)));

        Assert.Equal([2], requestedPages);
        Assert.Single(provider.Calls);
        Assert.Empty(cut.FindAll("nav[aria-label='Data pages'] button[aria-current]"));
        Assert.Empty(cut.FindAll("nav[aria-label='Data pages'] button[aria-label^='Go to page']"));
        Assert.Equal("false", cut.Find("table").GetAttribute("aria-busy"));
        Assert.Contains("No data", cut.Find("tbody").TextContent);
    }

    [Fact]
    public void AcceptedKnownTotalShrinkCorrectsThenAcceptsTheLastValidPage()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var query = new BzsGridQuery(page: 5, searchText: "accepted search");
        IRenderedComponent<BzsDataGrid<Row>>? cut = null;
        cut = RenderProviderGrid(
            context,
            provider,
            query: query,
            configure: parameters => parameters.Add(component => component.QueryChanged, requested =>
                {
                    query = requested;
                    cut!.Render(updated => updated.Add(component => component.Query, requested));
                }));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(41, "Previously accepted")], totalCount: 50));
        cut.WaitForAssertion(() => Assert.Contains("Previously accepted", cut.Find("tbody").TextContent));

        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(
            page: 5,
            searchText: query.SearchText,
            sorts: [new("name", BzsDataGridSortDirection.Ascending)])));
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        provider.Calls.Last().Completion.SetResult(new BzsDataGridResult<Row>([], totalCount: 20));

        cut.WaitForAssertion(() => Assert.Equal(2, query.Page));
        Assert.Equal("accepted search", query.SearchText);
        Assert.Equal("name", Assert.Single(query.Sorts).ColumnKey);
        cut.WaitForAssertion(() => Assert.Equal(3, provider.Calls.Count));
        Assert.Contains("Previously accepted", cut.Find("tbody").TextContent);
        provider.Calls.Last().Completion.SetResult(
            new BzsDataGridResult<Row>([new(11, "Corrected page")], totalCount: 20));

        cut.WaitForAssertion(() => Assert.Contains("Corrected page", cut.Find("tbody").TextContent));
        Assert.Equal("2", cut.Find("button[aria-current='page']").TextContent.Trim());
    }

    [Fact]
    public void FilterEditorRequestsControlledSnapshotAndStaysOutsideTheMenu()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request => new BzsDataGridResult<Row>([], false));
        IReadOnlyList<BzsDataGridFilter>? requested = null;
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters => parameters.Add(component => component.QueryChanged, value => requested = value.Filters));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));

        cut.Find("button[aria-label='Name column menu']").Click();
        var operatorOptions = cut.FindAll("[role='radiogroup'][aria-label='Name filter operator'] button[role='radio']");
        Assert.Equal(
            new[] { "Contains", "Does not contain", "Starts with", "Ends with", "Equals", "Is empty", "Is not empty" },
            operatorOptions.Select(option => option.TextContent.Trim()));
        operatorOptions.Single(option => option.TextContent.Trim() == "Starts with").Click();
        var input = cut.Find("input[aria-label='Name filter value']");
        Assert.Null(input.Closest("[role='menu']"));
        input.Input("Ada");
        cut.Find("button[aria-label='Apply Name filter']").Click();

        var filter = Assert.IsType<BzsDataGridTextFilter>(Assert.Single(requested!));
        Assert.Equal("Ada", filter.Value);
        Assert.Equal(BzsDataGridTextOperator.StartsWith, filter.Operator);
        Assert.Empty(cut.Instance.Query!.Filters);
        Assert.Single(provider.Calls);

        cut.Find("button[aria-label='Name column menu']").Click();
        Assert.Contains("Sort ascending", cut.Find("[role='group']").TextContent);
        Assert.Contains("Clear filter", cut.Find("[role='group']").TextContent);
    }

    [Fact]
    public void EditingATextFilterPreservesItsCaseSensitivity()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request => new BzsDataGridResult<Row>([], false));
        IReadOnlyList<BzsDataGridFilter>? requested = null;
        var cut = RenderProviderGrid(
            context,
            provider,
            filters: [new BzsDataGridTextFilter("name", "Ada", caseSensitive: true)],
            configure: parameters => parameters.Add(component => component.QueryChanged, value => requested = value.Filters));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));

        cut.Find("button[aria-label='Name column menu']").Click();
        cut.Find("input[aria-label='Name filter value']").Input("Grace");
        cut.Find("button[aria-label='Apply Name filter']").Click();

        var filter = Assert.IsType<BzsDataGridTextFilter>(Assert.Single(requested!));
        Assert.Equal("Grace", filter.Value);
        Assert.True(filter.CaseSensitive);
    }

    [Fact]
    public void RejectedClearFilterRetainsDraftUntilTheControlledFilterIsRemoved()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request => new BzsDataGridResult<Row>([], false));
        IReadOnlyList<BzsDataGridFilter>? requested = null;
        var cut = RenderProviderGrid(
            context,
            provider,
            filters: [new BzsDataGridTextFilter("name", "Ada")],
            configure: parameters => parameters.Add(component => component.QueryChanged, value => requested = value.Filters));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));

        cut.Find("button[aria-label='Name column menu']").Click();
        cut.Find("button[aria-label='Clear Name filter']").Click();

        Assert.Empty(requested!);
        cut.Find("button[aria-label='Name column menu']").Click();
        Assert.Equal("Ada", cut.Find("input[aria-label='Name filter value']").GetAttribute("value"));

        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery()));
        Assert.Equal(string.Empty, cut.Find("input[aria-label='Name filter value']").GetAttribute("value"));
    }

    [Theory]
    [InlineData(true, "是")]
    [InlineData(false, "否")]
    public void BooleanFilterSummaryUsesTheActiveUiCulture(bool value, string expectedSummaryValue)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("zh-Hans");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-Hans");
            using var context = CreateContext();
            var provider = new RecordingProvider(_ => new BzsDataGridResult<Row>([], hasNextPage: false));
            var cut = context.Render<BzsDataGrid<Row>>(parameters => parameters
                .Add(component => component.Provider, provider)
                .Add(component => component.Query, new BzsGridQuery(filters: [new BzsDataGridBooleanFilter("enabled", value)]))
                .Add(component => component.ChildContent, BuildBooleanColumn()));

            cut.WaitForAssertion(() => Assert.Single(provider.Calls));
            Assert.Contains(
                expectedSummaryValue,
                cut.Find("button[aria-label='清除 Enabled 筛选']").TextContent,
                StringComparison.Ordinal);

            cut.Find("button[aria-label='Enabled 列菜单']").Click();
            var options = cut.FindAll("[role='radiogroup'][aria-label='Enabled 筛选值'] button[role='radio']");
            Assert.Equal(
                ["任意", "是", "否"],
                options.Select(option => option.TextContent.Trim()));
            Assert.Equal(
                expectedSummaryValue,
                Assert.Single(options, option => option.GetAttribute("aria-checked") == "true").TextContent.Trim());
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void ProviderFailureRetainsAcceptedRowsAndRetryUsesTheCurrentRequest()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var failures = new List<Exception>();
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters => parameters.Add(component => component.ProviderFailed, failures.Add));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Accepted")], true));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(page: 2)));
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        provider.Calls.Last().Completion.SetException(new InvalidOperationException("private detail"));
        cut.WaitForAssertion(() => Assert.Single(failures));

        Assert.Contains("Accepted", cut.Find("tbody").TextContent);
        Assert.DoesNotContain("private detail", cut.Markup);
        cut.Find("[role='alert'] button").Click();
        cut.WaitForAssertion(() => Assert.Equal(3, provider.Calls.Count));
        Assert.Equal(2, provider.Calls.Last().Request.Page);
    }

    [Fact]
    public void InitialFailureWithErrorTemplateStillOffersRetry()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(_ => throw new InvalidOperationException("private detail"));
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters => parameters.Add(
                component => component.ErrorTemplate,
                error => builder => builder.AddContent(0, $"Custom: {error.Message}")));

        cut.WaitForAssertion(() => Assert.Contains("Custom: private detail", cut.Find("tbody").TextContent));
        cut.Find("tbody button").Click();

        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
    }

    [Fact]
    public async Task ProviderFailureCommitsErrorBeforeCallbackAndSurvivesDisposalDuringCallback()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var callbackStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbackFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        IRenderedComponent<BzsDataGrid<Row>>? cut = null;
        cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters => parameters.Add(component => component.ProviderFailed, async _ =>
            {
                callbackStarted.SetResult();
                await cut!.Instance.DisposeAsync();
                callbackFinished.SetResult();
            }));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetException(new InvalidOperationException("private detail"));

        await callbackStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Contains("Data could not be loaded", cut.Markup);
        await callbackFinished.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InvalidProviderItemKeysFailRetryablyAndRetainAcceptedRows(bool nullKey)
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var failures = new List<Exception>();
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters =>
            {
                parameters.Add(
                    component => component.ItemKey,
                    nullKey
                        ? row => row.Id == 0 ? null : row.Id
                        : row => row.Id == 1 ? row.Id : 0);
                parameters.Add(component => component.ProviderFailed, failures.Add);
            });
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Accepted")], hasNextPage: true));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(page: 2)));
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        provider.Calls.Last().Completion.SetResult(nullKey
            ? new BzsDataGridResult<Row>([new(0, "Null key")], hasNextPage: false)
            : new BzsDataGridResult<Row>([new(2, "Duplicate one"), new(3, "Duplicate two")], hasNextPage: false));

        cut.WaitForAssertion(() => Assert.Single(failures));
        Assert.Contains(nullKey ? "returned null" : "duplicate key", failures[0].Message, StringComparison.Ordinal);
        Assert.Contains("Accepted", cut.Find("tbody").TextContent);
        Assert.DoesNotContain(nullKey ? "Null key" : "Duplicate one", cut.Find("tbody").TextContent);
        cut.Find("[role='alert'] button").Click();
        cut.WaitForAssertion(() => Assert.Equal(3, provider.Calls.Count));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RetainedPagerRetriesAFailedControlledPageForKnownAndUnknownTotals(bool knownTotal)
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var cut = RenderProviderGrid(context, provider);
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        provider.Calls.Single().Completion.SetResult(knownTotal
            ? new BzsDataGridResult<Row>([new(1, "Accepted")], totalCount: 20)
            : new BzsDataGridResult<Row>([new(1, "Accepted")], hasNextPage: true));
        cut.WaitForAssertion(() => Assert.Contains("Accepted", cut.Find("tbody").TextContent));

        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(page: 2)));
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        provider.Calls.Last().Completion.SetException(new InvalidOperationException("page failed"));
        cut.WaitForAssertion(() => Assert.Contains("Data could not be loaded", cut.Find("[role='alert']").TextContent));

        var next = knownTotal
            ? cut.Find("button[aria-label='Go to next page']")
            : cut.Find("button[aria-label='Next page']");
        Assert.False(next.HasAttribute("disabled"));
        next.Click();

        cut.WaitForAssertion(() => Assert.Equal(3, provider.Calls.Count));
        Assert.Equal(2, provider.Calls.Last().Request.Page);
    }

    [Fact]
    public void ProviderAriaSortTracksOnlyTheAcceptedRequest()
    {
        using var context = CreateContext();
        var provider = new ControllableProvider();
        var ascending = new BzsDataGridSort("name", BzsDataGridSortDirection.Ascending);
        var descending = new BzsDataGridSort("name", BzsDataGridSortDirection.Descending);
        var cut = RenderProviderGrid(
            context,
            provider,
            query: new BzsGridQuery(sorts: [ascending]));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));
        Assert.Empty(cut.FindAll("th[aria-sort]"));

        provider.Calls.Single().Completion.SetResult(
            new BzsDataGridResult<Row>([new(1, "Accepted")], hasNextPage: false));
        cut.WaitForAssertion(() => Assert.Equal("ascending", cut.Find("th[aria-sort]").GetAttribute("aria-sort")));

        cut.Render(parameters => parameters.Add(component => component.Query, new BzsGridQuery(sorts: [descending])));
        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        Assert.Equal("ascending", cut.Find("th[aria-sort]").GetAttribute("aria-sort"));

        provider.Calls.Last().Completion.SetException(new InvalidOperationException("sort failed"));
        cut.WaitForAssertion(() => Assert.Contains("Data could not be loaded", cut.Find("[role='alert']").TextContent));
        Assert.Equal("ascending", cut.Find("th[aria-sort]").GetAttribute("aria-sort"));
    }

    [Fact]
    public void MultipleSelectionPreservesItemsFromOtherProviderPages()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(2, "Second page")], false));
        var firstPageSelection = new Row(1, "First page");
        IReadOnlyList<Row>? requested = null;
        var cut = RenderProviderGrid(
            context,
            provider,
            page: 2,
            configure: parameters =>
            {
                parameters.Add(component => component.ItemKey, row => row.Id);
                parameters.Add(component => component.Selection, new BzsGridSelection<Row>(BzsDataGridSelectionMode.Multiple, new[] { firstPageSelection }));
                parameters.Add(component => component.SelectionChanged, value => requested = value.Items);
            });
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("tbody input[type='checkbox']")));

        cut.Find("tbody input[type='checkbox']").Change(true);

        var selection = Assert.IsAssignableFrom<IReadOnlyList<Row>>(requested);
        Assert.Equal([1, 2], selection.Select(static row => row.Id));
        Assert.Same(firstPageSelection, selection[0]);
    }

    [Fact]
    public void PageSizeChangeSubmitsOneResetQuery()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request => new BzsDataGridResult<Row>([], false));
        IRenderedComponent<BzsDataGrid<Row>>? cut = null;
        var changes = new List<BzsGridQuery>();
        cut = RenderProviderGrid(context, provider, page: 2, configure: parameters =>
            parameters.Add(component => component.QueryChanged, requested =>
            {
                changes.Add(requested);
                cut!.Render(updated => updated.Add(component => component.Query, requested));
            }));
        cut.WaitForAssertion(() => Assert.Single(provider.Calls));

        cut.Find("button[aria-label='Rows per page']").Click();
        cut.FindAll("[role='listbox'][aria-label='Rows per page'] button[role='option']")
            .Single(option => option.TextContent.Trim() == "25")
            .Click();

        cut.WaitForAssertion(() => Assert.Equal(2, provider.Calls.Count));
        Assert.Equal(1, provider.Calls.Last().Page);
        Assert.Equal(25, provider.Calls.Last().PageSize);
        Assert.Single(changes);
    }

    [Fact]
    public void ReplacingTheProviderCancelsOldWorkAndClearsItsAcceptedState()
    {
        using var context = CreateContext();
        var firstProvider = new ControllableProvider();
        var secondProvider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(2, "Replacement")], false));
        var cut = RenderProviderGrid(context, firstProvider);
        cut.WaitForAssertion(() => Assert.Single(firstProvider.Calls));
        var oldCall = firstProvider.Calls.Single();

        cut.Render(parameters => parameters.Add(component => component.Provider, secondProvider));

        cut.WaitForAssertion(() => Assert.Contains("Replacement", cut.Find("tbody").TextContent));
        Assert.True(oldCall.CancellationToken.IsCancellationRequested);
        oldCall.Completion.SetResult(new BzsDataGridResult<Row>([new(1, "Old")], false));
        cut.WaitForAssertion(() => Assert.DoesNotContain("Old", cut.Find("tbody").TextContent));
    }

    [Fact]
    public void UnknownTotalsExposeOnlyPreviousAndNextCommands()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>([new(2, "Last")], hasNextPage: false));
        var cut = RenderProviderGrid(context, provider, page: 2);
        cut.WaitForAssertion(() => Assert.Contains("Last", cut.Find("tbody").TextContent));

        var pager = cut.Find("nav[aria-label='Data pages']");
        Assert.Equal(2, pager.QuerySelectorAll("button").Length);
        Assert.False(pager.QuerySelector("button[aria-label='Previous page']")!.HasAttribute("disabled"));
        Assert.True(pager.QuerySelector("button[aria-label='Next page']")!.HasAttribute("disabled"));
    }

    [Fact]
    public async Task StaticSsrRendersHeadersAndLoadingStateWithoutInvokingTheProvider()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(request => new BzsDataGridResult<Row>([], false));
        await using var renderer = new HtmlRenderer(
            context.Services,
            context.Services.GetRequiredService<ILoggerFactory>());
        var parameters = ParameterView.FromDictionary(new Dictionary<string, object?>
        {
            [nameof(BzsDataGrid<Row>.Provider)] = provider,
            [nameof(BzsDataGrid<Row>.ChildContent)] = BuildColumns(),
        });

        var html = await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await renderer.RenderComponentAsync<BzsDataGrid<Row>>(parameters);
            return output.ToHtmlString();
        });

        Assert.Empty(provider.Calls);
        Assert.Contains("<th", html, StringComparison.Ordinal);
        Assert.Contains("Loading data", html, StringComparison.Ordinal);
    }

    [Fact]
    public void InvalidProviderResultBecomesObservableRetryableError()
    {
        using var context = CreateContext();
        var failures = new List<Exception>();
        var provider = new RecordingProvider(request =>
            new BzsDataGridResult<Row>(
                Enumerable.Range(1, 11).Select(index => new Row(index, $"Row {index}")).ToArray(),
                hasNextPage: false));
        var cut = RenderProviderGrid(
            context,
            provider,
            configure: parameters => parameters.Add(component => component.ProviderFailed, failures.Add));

        cut.WaitForAssertion(() => Assert.Single(failures));
        Assert.Contains("Data could not be loaded", cut.Markup);
        Assert.DoesNotContain(failures[0].Message, cut.Markup);
        Assert.Equal("Retry", cut.Find("tbody button").TextContent.Trim());
    }

    private static BunitContext CreateContext()
    {
        var context = new BunitContext();
        context.Services.AddBzsBlazor();
        context.Renderer.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        var module = context.JSInterop.SetupModule(BzsAnchoredOverlaySession.ModulePath);
        module.SetupVoid(BzsAnchoredOverlaySession.InitializeMethod, _ => true).SetVoidResult();
        module.SetupVoid(BzsAnchoredOverlaySession.SetOpenMethod, _ => true).SetVoidResult();
        module.SetupVoid(BzsAnchoredOverlaySession.DisposeMethod, _ => true).SetVoidResult();
        return context;
    }

    [Fact]
    public async Task LayoutChangesLeaveTheProviderRequestAndSelectionIntact()
    {
        using var context = CreateContext();
        var provider = new RecordingProvider(_ => new BzsDataGridResult<Row>([new(1, "Ada")], false));
        var selection = new BzsGridSelection<Row>(BzsDataGridSelectionMode.Single, [new(1, "Earlier Ada")]);
        BzsGridColumnLayout[] columns = [new("name", width: 160, sticky: BzsDataGridColumnSticky.Start)];
        var layout = new BzsGridLayout(columns);
        var proposals = new List<BzsGridLayout>();
        var cut = RenderProviderGrid(context, provider, query: new BzsGridQuery(searchText: "Ada"), configure: parameters => parameters
            .Add(component => component.ItemKey, row => row.Id)
            .Add(component => component.Selection, selection)
            .Add(component => component.Layout, layout)
            .Add(component => component.LayoutChanged, proposals.Add)
            .Add(component => component.ShowColumnChooser, true)
            .Add(component => component.ResizableColumns, true));
        cut.WaitForAssertion(() => Assert.Contains("Ada", cut.Find("tbody").TextContent));

        await cut.InvokeAsync(() => cut.Instance.ReportColumnResizedAsync("name", 240));

        var resized = Assert.Single(proposals);
        Assert.Equal(240, Assert.Single(resized.Columns).Width);
        Assert.Equal(160, Assert.Single(columns).Width);
        Assert.Equal("160px", cut.Find("thead th[data-bzs-data-grid-column='name']").GetAttribute("data-bzs-width"));
        Assert.Equal("start", cut.Find("tbody td[data-bzs-data-grid-column='name']").GetAttribute("data-bzs-sticky"));

        cut.Render(parameters => parameters.Add(component => component.Layout, resized));
        Assert.Equal("240px", cut.Find("thead th[data-bzs-data-grid-column='name']").GetAttribute("data-bzs-width"));

        cut.Find("button[aria-label='Columns']").Click();
        cut.Find("[data-bzs-data-grid-chooser-option='name'] input").Change(false);
        Assert.False(Assert.Single(proposals[1].Columns).Visible);
        Assert.Contains("Ada", cut.Find("tbody").TextContent);

        cut.Render(parameters => parameters.Add(component => component.Layout, proposals[1]));
        Assert.Empty(cut.FindAll("[data-bzs-data-grid-column='name']"));
        Assert.True(cut.Find("tbody input[type='radio']").HasAttribute("checked"));
        Assert.Same(selection, cut.Instance.Selection);
        Assert.Equal("Ada", Assert.Single(provider.Calls).SearchText);
    }

    private static IRenderedComponent<BzsDataGrid<Row>> RenderProviderGrid(
        BunitContext context,
        IBzsDataGridProvider<Row> provider,
        int page = 1,
        IReadOnlyList<BzsDataGridFilter>? filters = null,
        Action<ComponentParameterCollectionBuilder<BzsDataGrid<Row>>>? configure = null,
        BzsGridQuery? query = null) =>
        context.Render<BzsDataGrid<Row>>(parameters =>
        {
            parameters.Add(component => component.Provider, provider);
            parameters.Add(component => component.Query, query ?? new BzsGridQuery(page, filters: filters));
            parameters.Add(component => component.ChildContent, BuildColumns());
            configure?.Invoke(parameters);
        });

    private static AngleSharp.Dom.IElement SelectAll(IRenderedComponent<BzsDataGrid<Row>> cut) =>
        cut.Find("thead input[type='checkbox']");

    private static RenderFragment BuildColumns() => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddAttribute(1, nameof(BzsDataGridColumn<Row>.Key), "name");
        builder.AddAttribute(2, nameof(BzsDataGridColumn<Row>.Title), "Name");
        builder.AddAttribute(3, nameof(BzsDataGridColumn<Row>.ValueSelector), (Func<Row, object?>)(row => row.Name));
        builder.AddAttribute(4, nameof(BzsDataGridColumn<Row>.Sortable), true);
        builder.AddAttribute(5, nameof(BzsDataGridColumn<Row>.FilterKind), BzsDataGridFilterKind.Text);
        builder.CloseComponent();
    };

    private static RenderFragment BuildBooleanColumn() => builder =>
    {
        builder.OpenComponent<BzsDataGridColumn<Row>>(0);
        builder.AddAttribute(1, nameof(BzsDataGridColumn<Row>.Key), "enabled");
        builder.AddAttribute(2, nameof(BzsDataGridColumn<Row>.Title), "Enabled");
        builder.AddAttribute(3, nameof(BzsDataGridColumn<Row>.ValueSelector), (Func<Row, object?>)(_ => true));
        builder.AddAttribute(4, nameof(BzsDataGridColumn<Row>.FilterKind), BzsDataGridFilterKind.Boolean);
        builder.CloseComponent();
    };

    private sealed class RecordingProvider(
        Func<BzsDataGridRequest, BzsDataGridResult<Row>> resultFactory) : IBzsDataGridProvider<Row>
    {
        internal ConcurrentQueue<BzsDataGridRequest> Calls { get; } = new();

        public ValueTask<BzsDataGridResult<Row>> GetItemsAsync(
            BzsDataGridRequest request,
            CancellationToken cancellationToken)
        {
            Calls.Enqueue(request);
            return ValueTask.FromResult(resultFactory(request));
        }
    }

    private sealed class ControllableProvider : IBzsDataGridProvider<Row>
    {
        internal ConcurrentQueue<ProviderCall> Calls { get; } = new();

        public ValueTask<BzsDataGridResult<Row>> GetItemsAsync(
            BzsDataGridRequest request,
            CancellationToken cancellationToken)
        {
            var call = new ProviderCall(request, cancellationToken);
            Calls.Enqueue(call);
            return new ValueTask<BzsDataGridResult<Row>>(call.Completion.Task);
        }
    }

    private sealed record ProviderCall(BzsDataGridRequest Request, CancellationToken CancellationToken)
    {
        internal TaskCompletionSource<BzsDataGridResult<Row>> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    private sealed record Row(int Id, string Name);
}
