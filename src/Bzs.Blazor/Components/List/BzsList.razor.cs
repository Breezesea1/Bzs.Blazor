using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Renders a keyed collection with typed item content and optional item actions.</summary>
public sealed partial class BzsList<TItem, TKey> where TKey : notnull
{
    private Row[] _rows = [];
    private Dictionary<TKey, int> _indices = [];
    private BzsListVirtualization? _previousSettings;
    private ElementReference _viewport;
    private BzsJsModule? _module;
    private DotNetObjectReference<BrowserEvents>? _browser;
    private int _first;
    private int _visibleCount;
    private int _activeIndex = -1;
    private int _generation;
    private int _focusRevision;
    private bool _disposed;

    [Inject] private IStringLocalizer<CollectionResources> Text { get; set; } = default!;

    /// <summary>Gets or sets the accessible name of the list.</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>Gets or sets the items in display order.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>Gets or sets the unique, stable key selector. Keys use their default equality comparer.</summary>
    [Parameter, EditorRequired] public Func<TItem, TKey> ItemKey { get; set; } = default!;

    /// <summary>Gets or sets the accessible item name, defaulting to the item's string representation.</summary>
    [Parameter] public Func<TItem, string>? ItemName { get; set; }

    /// <summary>Gets or sets typed item content. Action content must be noninteractive.</summary>
    [Parameter] public RenderFragment<TItem>? ItemTemplate { get; set; }

    /// <summary>Gets or sets the content shown when the list is empty.</summary>
    [Parameter] public RenderFragment? EmptyContent { get; set; }

    /// <summary>Gets or sets the action requested when a visitor activates an item.</summary>
    [Parameter] public EventCallback<BzsListItemActivation<TItem, TKey>> ItemActivated { get; set; }

    /// <summary>Gets or sets the accepted pressed state for items that act as toggle buttons.</summary>
    [Parameter] public Func<TItem, bool>? IsItemSelected { get; set; }

    /// <summary>Gets or sets fixed-height local windowing. Null renders the ordinary list.</summary>
    [Parameter] public BzsListVirtualization? Virtualization { get; set; }

    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Text["CollectionList"].Value : Label;
    private string ViewportClass => Virtualization is null ? "bzs-list" : "bzs-list bzs-list--virtual";
    private bool ActiveIsRendered => _activeIndex >= Start && _activeIndex < End;
    private bool ViewportIsTabStop => ItemActivated.HasDelegate ? !ActiveIsRendered : Virtualization is not null;
    private int Start => Virtualization is { } settings ? Math.Max(0, _first - settings.Overscan) : 0;
    private int End => Virtualization is { } settings
        ? (int)Math.Min(_rows.Length, (long)_first + _visibleCount + settings.Overscan)
        : _rows.Length;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(ItemKey);
        var previous = _rows;
        var previousFirst = _first;
        var activeWasRendered = _activeIndex >= 0 && (_previousSettings is null ||
            (_activeIndex >= Math.Max(0, previousFirst - _previousSettings.Overscan)
             && _activeIndex < (long)previousFirst + _visibleCount + _previousSettings.Overscan));
        var indices = new Dictionary<TKey, int>(Items.Count);
        var rows = new Row[Items.Count];
        var sameOrder = previous.Length == rows.Length;
        for (var index = 0; index < rows.Length; index++)
        {
            var item = Items[index];
            var key = ItemKey(item);
            if (key is null || !indices.TryAdd(key, index))
            {
                throw new InvalidOperationException("List item keys must be non-null and unique.");
            }
            rows[index] = new(key, item);
            sameOrder = sameOrder && EqualityComparer<TKey>.Default.Equals(key, previous[index].Key);
        }

        _rows = rows;
        _indices = indices;
        _activeIndex = ReconcileIndex(previous, _activeIndex);
        if (!sameOrder || _previousSettings != Virtualization)
        {
            _generation++;
            if (Virtualization is { } settings)
            {
                _visibleCount = (int)Math.Ceiling((double)settings.ViewportHeight / settings.ItemHeight) + 1;
                _first = _previousSettings is null ? 0 : Math.Max(0, ReconcileIndex(previous, previousFirst));
                _first = ClampFirst(_first);
                if (activeWasRendered && !ActiveIsRendered) Reveal(_activeIndex);
            }
            else
            {
                _first = 0;
            }
            _previousSettings = Virtualization;
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || (_module is null && Virtualization is null && !ItemActivated.HasDelegate)) return;
        _module ??= new(JS, "./_content/Bzs.Blazor/Components/List/BzsList.razor.js", LoggerFactory);
        _browser ??= DotNetObjectReference.Create(new BrowserEvents(this));
        await _module.TryInvokeVoidAsync("update", _viewport, _browser, _generation, _first,
            Virtualization?.ViewportHeight ?? 0, Virtualization?.ItemHeight ?? 0, _focusRevision);
    }

    private int ReconcileIndex(Row[] previous, int index)
    {
        if (index >= 0 && index < previous.Length && _indices.TryGetValue(previous[index].Key, out var current))
        {
            return current;
        }
        return _rows.Length == 0 ? -1 : Math.Clamp(index, 0, _rows.Length - 1);
    }

    private int ClampFirst(int first) =>
        Math.Clamp(first, 0, Math.Max(0, _rows.Length - Math.Max(1, _visibleCount - 2)));

    private void Reveal(int index)
    {
        if (Virtualization is null || index < 0) return;
        var fullItems = Math.Max(1, Virtualization.ViewportHeight / Virtualization.ItemHeight);
        if (index < _first) _first = ClampFirst(index);
        else if (index >= (long)_first + fullItems) _first = ClampFirst(index - fullItems + 1);
    }

    private void SetActive(TKey key)
    {
        if (_indices.TryGetValue(key, out var current)) _activeIndex = current;
    }

    private string NameOf(TItem item)
    {
        var name = ItemName?.Invoke(item) ?? item?.ToString();
        return string.IsNullOrWhiteSpace(name) ? Text["CollectionItem"].Value : name;
    }

    private Task ActivateAsync(TKey key)
    {
        if (_disposed || !_indices.TryGetValue(key, out var index)) return Task.CompletedTask;
        var item = _rows[index].Item;
        _activeIndex = index;
        return ItemActivated.InvokeAsync(new(key, item, NameOf(item)));
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            if (_module is not null)
            {
                if (_module.IsLoaded) await _module.TryInvokeVoidAsync("disconnect", _viewport);
                await _module.DisposeAsync();
            }
        }
        finally
        {
            _browser?.Dispose();
        }
    }

    private readonly record struct Row(TKey Key, TItem Item);

    private sealed class BrowserEvents(BzsList<TItem, TKey> owner)
    {
        [JSInvokable]
        public Task ReportWindowAsync(int generation, int first, int count) => owner.InvokeAsync(() =>
        {
            if (owner._disposed || owner.Virtualization is not { } settings || generation != owner._generation || count < 1) return;
            var maximum = (int)Math.Ceiling((double)settings.ViewportHeight / settings.ItemHeight) + 1;
            count = Math.Min(count, maximum);
            if (owner._first == first && owner._visibleCount == count) return;
            owner._visibleCount = count;
            owner._first = owner.ClampFirst(first);
            owner.StateHasChanged();
        });

        [JSInvokable]
        public Task NavigateAsync(int generation, int origin, string key) => owner.InvokeAsync(() =>
        {
            if (owner._disposed || generation != owner._generation || !owner.ItemActivated.HasDelegate || owner._rows.Length == 0) return;
            var current = origin < 0 ? owner._first : Math.Clamp(origin, 0, owner._rows.Length - 1);
            var page = owner.Virtualization is { } settings ? Math.Max(1, settings.ViewportHeight / settings.ItemHeight) : 10;
            var next = key switch
            {
                "ArrowUp" => current - 1L,
                "ArrowDown" => origin < 0 ? current : current + 1L,
                "PageUp" => current - (long)page,
                "PageDown" => current + (long)page,
                "Home" => 0,
                "End" => owner._rows.Length - 1,
                _ => current,
            };
            owner._activeIndex = (int)Math.Clamp(next, 0, owner._rows.Length - 1);
            owner.Reveal(owner._activeIndex);
            owner._focusRevision++;
            owner.StateHasChanged();
        });
    }
}
