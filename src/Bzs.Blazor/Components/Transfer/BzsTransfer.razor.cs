using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Transfers keyed records between available and chosen lists with consumer-owned membership.</summary>
public sealed partial class BzsTransfer<TItem, TKey> where TKey : notnull
{
    private readonly string _id = $"bzs-transfer-{Guid.NewGuid():N}";
    private readonly HashSet<TKey> _sourceSelection = [];
    private readonly HashSet<TKey> _targetSelection = [];
    private HashSet<TKey> _knownKeys = [];
    private HashSet<TKey> _target = [];
    private TKey[] _targetOrder = [];
    private TKey[] _itemOrder = [];
    private TItem[] _sourceItems = [];
    private TItem[] _targetItems = [];
    private Move? _pending;
    private MoveResult? _result;
    private bool _moving;

    [Inject] private IStringLocalizer<CollectionResources> Text { get; set; } = default!;

    /// <summary>Gets or sets the accessible name of the transfer control.</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>Gets or sets the label of the available list.</summary>
    [Parameter] public string? SourceLabel { get; set; }

    /// <summary>Gets or sets the label of the chosen list.</summary>
    [Parameter] public string? TargetLabel { get; set; }

    /// <summary>Gets or sets all available and chosen records, in display order.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>Gets or sets the unique, stable key selector. Keys use their default equality comparer.</summary>
    [Parameter, EditorRequired] public Func<TItem, TKey> ItemKey { get; set; } = default!;

    /// <summary>Gets or sets the accessible item name, defaulting to the item's string representation.</summary>
    [Parameter] public Func<TItem, string>? ItemName { get; set; }

    /// <summary>Gets or sets typed, noninteractive content for items on both sides.</summary>
    [Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>Gets or sets an optional display filter. Selected records remain selected when filtered out.</summary>
    [Parameter] public Func<TItem, bool>? Filter { get; set; }

    /// <summary>Gets or sets the accepted keys on the chosen side.</summary>
    [Parameter] public IReadOnlyList<TKey> TargetKeys { get; set; } = [];

    /// <summary>Gets or sets the callback that proposes the complete chosen membership.</summary>
    [Parameter] public EventCallback<IReadOnlyList<TKey>> TargetKeysChanged { get; set; }

    /// <summary>Gets or sets optional fixed-height virtualisation for both lists.</summary>
    [Parameter] public BzsListVirtualization? Virtualization { get; set; }

    /// <summary>Gets or sets the action button size.</summary>
    [Parameter] public BzsSize Size { get; set; } = BzsSize.Medium;

    /// <summary>Gets or sets whether selections and moves are unavailable.</summary>
    [Parameter] public bool Disabled { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-transfer");
    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Text["TransferLabel"].Value : Label;
    private string EffectiveSource => string.IsNullOrWhiteSpace(SourceLabel) ? Text["TransferSource"].Value : SourceLabel;
    private string EffectiveTarget => string.IsNullOrWhiteSpace(TargetLabel) ? Text["TransferTarget"].Value : TargetLabel;
    private string SourceCountId => $"{_id}-source-count";
    private string TargetCountId => $"{_id}-target-count";

    private string Announcement => _result switch
    {
        { Count: 0 } => Text["TransferDeclined"].Value,
        { Count: 1 } result => Text["TransferMovedOne", result.ToTarget ? EffectiveTarget : EffectiveSource].Value,
        { } result => Text["TransferMoved", result.Count, result.ToTarget ? EffectiveTarget : EffectiveSource].Value,
        _ => string.Empty,
    };

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(ItemKey);
        _targetOrder = TargetKeys.Distinct().ToArray();
        _target = _targetOrder.ToHashSet();
        var keys = new HashSet<TKey>();
        var order = new List<TKey>(Items.Count);
        var source = new List<TItem>();
        var target = new List<TItem>();
        foreach (var item in Items)
        {
            var key = ItemKey(item);
            if (key is null || !keys.Add(key))
            {
                throw new InvalidOperationException("Transfer item keys must be non-null and unique.");
            }
            order.Add(key);
            if (Filter?.Invoke(item) == false) continue;
            (_target.Contains(key) ? target : source).Add(item);
        }

        _knownKeys = keys;
        _itemOrder = order.ToArray();
        _sourceItems = source.ToArray();
        _targetItems = target.ToArray();
        _sourceSelection.RemoveWhere(key => !keys.Contains(key) || _target.Contains(key));
        _targetSelection.RemoveWhere(key => !keys.Contains(key) || !_target.Contains(key));
        UpdateAnnouncement();
    }

    private string AriaUnavailable(HashSet<TKey> selected) =>
        Disabled || _moving || !TargetKeysChanged.HasDelegate || selected.Count == 0 ? "true" : "false";

    private void Toggle(BzsListItemActivation<TItem, TKey> activation)
    {
        if (Disabled || !_knownKeys.Contains(activation.Key)) return;
        var selected = _target.Contains(activation.Key) ? _targetSelection : _sourceSelection;
        if (!selected.Add(activation.Key)) selected.Remove(activation.Key);
    }

    private async Task MoveAsync(bool toTarget)
    {
        var selected = toTarget ? _sourceSelection : _targetSelection;
        if (AriaUnavailable(selected) == "true") return;

        var keys = _itemOrder.Where(selected.Contains).ToArray();
        var proposed = toTarget ? _targetOrder.Concat(keys).ToArray() : _targetOrder.Where(key => !selected.Contains(key)).ToArray();
        _pending = new(keys, toTarget);
        _result = null;
        _moving = true;
        try
        {
            await TargetKeysChanged.InvokeAsync(Array.AsReadOnly(proposed));
        }
        finally
        {
            _moving = false;
            UpdateAnnouncement();
        }
    }

    private void UpdateAnnouncement()
    {
        if (_pending is not { } move) return;
        var moved = move.Keys.Count(key => _target.Contains(key) == move.ToTarget);
        // The controlled value can arrive in the parent render following the callback.
        if (!_moving || moved > 0)
        {
            _result = new(moved, move.ToTarget);
            if (moved == move.Keys.Length) _pending = null;
        }
    }

    private sealed record Move(TKey[] Keys, bool ToTarget);
    private sealed record MoveResult(int Count, bool ToTarget);
}
