using Bzs.Blazor.Components.DataGrid;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private BzsCurrentProviderCall<IReadOnlyList<TItem>>? _rangeCall;
    private object? _rangeAnchor;
    private BzsDataGridRangeRequest? _failedRange;
    private BzsDataGridRequest? _rangeCriteria;
    private long _rangeRequestVersion;
    private bool _rangeLoading;

    /// <summary>Gets or sets whether multiple selection supports extending a range with Shift.</summary>
    [Parameter]
    public bool RangeSelection { get; set; }

    /// <summary>Gets or sets the callback for the current range failure.</summary>
    [Parameter]
    public EventCallback<Exception> RangeSelectionFailed { get; set; }

    [Inject]
    private IStringLocalizer<GridResources> GridLocalizer { get; set; } = default!;

    private bool CanSelectRange => RangeSelection
        && CurrentSelectionMode == BzsDataGridSelectionMode.Multiple
        && (Provider is null || TreeChildren is null && Provider is IBzsDataGridRangeProvider<TItem>);

    private string RangeInstructionsId => $"{_instanceId}-range-instructions";

    private void SynchronizeRangeState()
    {
        if (!CanSelectRange)
        {
            if (_rangeCriteria is not null)
            {
                ResetRange();
                _rangeCriteria = null;
            }
            return;
        }

        var criteria = new BzsDataGridRequest(1, 1, filters: QueryFilters, sorts: EffectiveSorts,
            searchText: EffectiveSearchText, filterGroup: QueryFilterGroup);
        if (!ReferenceEquals(Provider, _sessionProvider)
            || !BzsDataGridRequestEquality.CriteriaEqual(_rangeCriteria, criteria))
        {
            ResetRange();
            _rangeCriteria = criteria;
        }
    }

    private void ResetRange(object? anchor = null)
    {
        _rangeAnchor = anchor;
        CancelPendingRange();
    }

    private void CancelPendingRange()
    {
        _rangeRequestVersion++;
        _rangeLoading = false;
        _failedRange = null;
        _rangeCall?.Cancel();
    }

    private Task HandleRangeClickAsync(TItem item, MouseEventArgs args)
    {
        if (!CanSelectRange)
        {
            return Task.CompletedTask;
        }

        var key = GetItemKey(item);
        var displayedQuery = Provider is null ? _rangeCriteria : AcceptedRequest;
        var current = displayedQuery is not null && BzsDataGridRequestEquality.CriteriaEqual(_rangeCriteria, displayedQuery);
        if (!args.ShiftKey || _rangeAnchor is null)
        {
            // A retained page can be selected while a replacement loads, but
            // its keys may not exist in the newly accepted query.
            ResetRange(current ? key : null);
            return RequestSelectionAsync(item);
        }

        return current ? RequestRangeAsync(new(displayedQuery!, _rangeAnchor, key)) : Task.CompletedTask;
    }

    private Task RetryRangeAsync() => _failedRange is { } request
        ? RequestRangeAsync(request)
        : Task.CompletedTask;

    private async Task RequestRangeAsync(BzsDataGridRangeRequest request)
    {
        // An explicit refresh can replace the retained rows without changing their query.
        if (_refreshCompletion is { IsCompleted: false })
        {
            return;
        }

        var version = ++_rangeRequestVersion;
        _rangeCall ??= new();
        _rangeLoading = true;
        _failedRange = null;
        var result = await _rangeCall.RunAsync(async cancellationToken =>
        {
            var items = Provider is IBzsDataGridRangeProvider<TItem> provider
                ? await provider.GetRangeAsync(request, cancellationToken)
                : GetLocalRange(request);
            if (items is null)
            {
                throw new InvalidOperationException("The DataGrid provider returned a null range.");
            }

            var snapshot = items.ToArray();
            ValidateItemKeys(snapshot);
            if (snapshot.Length == 0 || !RangeHasEndpoints(snapshot, request))
            {
                throw new InvalidOperationException("The range result must include both endpoints.");
            }
            return snapshot;
        });

        // A refresh or selection gesture can supersede the range before its continuation runs.
        if (_disposed || version != _rangeRequestVersion)
        {
            return;
        }

        switch (result)
        {
            case BzsCurrentProviderCallOutcome<IReadOnlyList<TItem>>.Succeeded success:
                _rangeLoading = false;
                var rangeByKey = success.Value.ToDictionary(GetItemKey, KeyComparer);
                var proposed = CurrentSelectedItems
                    .Select(item => rangeByKey.GetValueOrDefault(GetItemKey(item), item))
                    .Concat(success.Value)
                    .DistinctBy(GetItemKey, KeyComparer)
                    .ToArray();
                await SelectionChanged.InvokeAsync(new(CurrentSelectionMode, proposed));
                break;

            case BzsCurrentProviderCallOutcome<IReadOnlyList<TItem>>.Failed failure:
                _rangeLoading = false;
                _failedRange = request;
                await RangeSelectionFailed.InvokeAsync(failure.Error);
                break;
        }
    }

    private bool RangeHasEndpoints(IReadOnlyList<TItem> items, BzsDataGridRangeRequest request)
    {
        var first = GetItemKey(items[0]);
        var last = GetItemKey(items[^1]);
        return KeyComparer.Equals(first, request.AnchorKey) && KeyComparer.Equals(last, request.TargetKey)
            || KeyComparer.Equals(last, request.AnchorKey) && KeyComparer.Equals(first, request.TargetKey);
    }

    private IReadOnlyList<TItem> GetLocalRange(BzsDataGridRangeRequest request)
    {
        var ordered = PageSelectionRows(SortedItems);
        var start = -1;
        var end = -1;
        for (var index = 0; index < ordered.Count && (start < 0 || end < 0); index++)
        {
            var key = GetItemKey(ordered[index]);
            if (KeyComparer.Equals(key, request.AnchorKey))
            {
                start = index;
            }
            if (KeyComparer.Equals(key, request.TargetKey))
            {
                end = index;
            }
        }

        return start < 0 || end < 0 ? [] : ordered.Skip(Math.Min(start, end)).Take(Math.Abs(start - end) + 1).ToArray();
    }
}
