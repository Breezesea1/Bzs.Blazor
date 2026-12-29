namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private BzsGridVirtualization? _lastVirtualization;
    private BzsDataGridRequest? _virtualCriteria;
    private ElementReference _viewport;
    private int _viewportGeneration;
    private int _firstVisibleRow;
    private int _visibleRowCount;
    private bool _virtualInterop;

    /// <summary>Gets or sets fixed-height virtualisation over the complete accepted query.</summary>
    [Parameter]
    public BzsGridVirtualization? Virtualization { get; set; }

    private int VirtualTotal => Provider is null ? ClientItemCount : AcceptedTotalCount ?? 0;
    private int VirtualFirstVisible => Math.Min(_firstVisibleRow, Math.Max(0, VirtualTotal - 1));
    private int RequestedVirtualStart => Math.Max(0, VirtualFirstVisible - Virtualization!.Overscan);
    private int VirtualStart => Provider is null ? RequestedVirtualStart : AcceptedRequest?.Window?.StartIndex ?? 0;
    private int RequestedVirtualCount => (int)Math.Min(int.MaxValue, _visibleRowCount + 2L * Virtualization!.Overscan);
    private int VirtualCount => Math.Min(VirtualTotal - VirtualStart, RequestedVirtualCount);
    private BzsDataGridWindow? ProviderWindow => Virtualization is null
        ? null : new(RequestedVirtualStart, RequestedVirtualCount);

    private void SynchronizeVirtualParameters()
    {
        if (Virtualization is not { } settings)
        {
            if (_lastVirtualization is not null)
            {
                _viewportGeneration++;
            }
            _lastVirtualization = null;
            _virtualCriteria = null;
            return;
        }
        if (ItemKey is null || DetailTemplate is not null)
        {
            throw new InvalidOperationException("A virtualized DataGrid requires ItemKey and fixed-height rows without detail templates.");
        }

        var query = new BzsDataGridRequest(1, 1, filters: QueryFilters, sorts: EffectiveSorts,
            searchText: EffectiveSearchText, filterGroup: QueryFilterGroup);
        if (_lastVirtualization != settings || !ReferenceEquals(Provider, _sessionProvider)
            || !BzsDataGridRequestEquality.CriteriaEqual(_virtualCriteria, query))
        {
            if (_lastVirtualization is not null)
            {
                _viewportGeneration++;
            }
            _firstVisibleRow = 0;
            _visibleRowCount = (int)Math.Ceiling((double)settings.ViewportHeight / settings.RowHeight) + 1;
            _lastVirtualization = settings;
            _virtualCriteria = query;
        }
    }

    /// <summary>Updates the visible portion of the virtual query from the browser viewport.</summary>
    [JSInvokable]
    public Task ReportViewportAsync(int firstVisibleRow, int visibleRowCount, int generation)
    {
        if (_disposed || Virtualization is null || firstVisibleRow < 0 || visibleRowCount < 1
            || generation != _viewportGeneration
            || (_firstVisibleRow == firstVisibleRow && _visibleRowCount == visibleRowCount))
        {
            return Task.CompletedTask;
        }

        _firstVisibleRow = firstVisibleRow;
        _visibleRowCount = visibleRowCount;
        _providerSession?.ObserveRequest(DesiredProviderRequest());
        return InvokeAsync(StateHasChanged);
    }

    private async ValueTask SynchronizeVirtualViewportAsync()
    {
        if (Virtualization is { } settings)
        {
            _virtualInterop = true;
            _selfReference ??= DotNetObjectReference.Create(this);
            await GetInterop().TryInvokeVoidAsync("applyViewport", _viewport, _tableReference, _selfReference,
                settings.ViewportHeight, settings.RowHeight, _viewportGeneration);
        }
        else if (_virtualInterop)
        {
            _virtualInterop = false;
            await GetInterop().TryInvokeVoidAsync("disposeViewport", _viewport);
        }
    }

    private IReadOnlyList<TItem> GetLocalVirtualRows()
    {
        var sorted = SortedItems;
        var result = new TItem[VirtualCount];
        var start = VirtualStart;
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = sorted[start + index];
        }
        return result;
    }
}
