namespace Bzs.Blazor;

/// <summary>Renders typed, keyed records in a bounded fixed-height scrolling list.</summary>
public sealed partial class BzsVirtualList<TItem, TKey> where TKey : notnull
{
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

    /// <summary>Gets or sets the size and overscan of the fixed-height rendering window.</summary>
    [Parameter] public BzsListVirtualization Settings { get; set; } = new();
}
