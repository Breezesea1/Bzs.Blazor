using Bzs.Blazor.Components.Structure;

namespace Bzs.Blazor;

/// <summary>Browses named items in a responsive media area with controlled selection.</summary>
public sealed partial class BzsCarousel : BzsComponentBase, IAsyncDisposable
{
    private ElementReference _root;
    private BzsJsModule? _interaction;
    private int _index = -1;
    private bool _attached;
    private bool _disposed;

    /// <summary>Items in reading order, identified by unique stable ids.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsCarouselItem> Items { get; set; } = [];

    /// <summary>Accepted current item. When absent from the collection, the first item is shown.</summary>
    [Parameter] public string? CurrentId { get; set; }

    /// <summary>Requests a new item id without changing the supplied current id.</summary>
    [Parameter] public EventCallback<string> CurrentIdChanged { get; set; }

    /// <summary>Names the carousel region.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Aspect ratio shared by the item media areas.</summary>
    [Parameter] public BzsAspect Ratio { get; set; } = BzsAspect.Widescreen;

    /// <summary>Content of the displayed item.</summary>
    [Parameter] public RenderFragment<BzsCarouselItem>? ItemContent { get; set; }

    /// <summary>Optional content for an empty collection.</summary>
    [Parameter] public RenderFragment? EmptyContent { get; set; }

    private bool CanBrowse => Items.Count > 1;
    private BzsCarouselItem? Current => _index < 0 ? null : Items[_index];
    private string PositionLabel => Current is { } current
        ? BzsStructureResources.Format("CarouselPosition", current.Label, _index + 1, Items.Count)
        : BzsStructureResources.Get("NoCarouselItems");
    private static string PreviousLabel => BzsStructureResources.Get("PreviousCarouselItem");
    private static string NextLabel => BzsStructureResources.Get("NextCarouselItem");
    private static string SlideDescription => BzsStructureResources.Get("SlideDescription");

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildAttributes("bzs-carousel"), StringComparer.OrdinalIgnoreCase)
            {
                ["tabindex"] = "0",
                ["aria-roledescription"] = BzsStructureResources.Get("CarouselDescription"),
                ["data-bzs-carousel"] = Aria(CanBrowse),
            };
            if (!string.IsNullOrWhiteSpace(AccessibleName))
            {
                attributes["aria-label"] = AccessibleName.Trim();
            }
            else
            {
                attributes.TryAdd("aria-label", BzsStructureResources.Get("CarouselRegion"));
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Items);
        _index = Items.Count == 0 ? -1 : 0;
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < Items.Count; index++)
        {
            var item = Items[index];
            ArgumentNullException.ThrowIfNull(item);
            ArgumentException.ThrowIfNullOrWhiteSpace(item.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(item.Label);
            if (!ids.Add(item.Id))
            {
                throw new ArgumentException($"Carousel ids must be unique. Duplicate id '{item.Id}'.", nameof(Items));
            }
            if (item.Id == CurrentId)
            {
                _index = index;
            }
        }
    }

    private Task MoveAsync(int offset) => CanBrowse
        ? SelectAsync((_index + offset + Items.Count) % Items.Count) : Task.CompletedTask;

    private Task SelectAsync(int index) => CanBrowse && index != _index
        ? CurrentIdChanged.InvokeAsync(Items[index].Id) : Task.CompletedTask;

    private static string Aria(bool value) => value ? "true" : "false";

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _attached)
        {
            return;
        }

        _interaction ??= new BzsJsModule(JS, "./_content/Bzs.Blazor/Components/Carousel/BzsCarousel.razor.js",
            options: new(TreatObjectDisposedAsTransient: true));
        _attached = await _interaction.TryInvokeVoidAsync("attach", _root);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _disposed = true;
        if (_interaction is null)
        {
            return;
        }

        try
        {
            if (_interaction.IsLoaded)
            {
                await _interaction.TryInvokeVoidAsync("detach", _root);
            }
        }
        finally
        {
            await _interaction.DisposeAsync();
        }
    }
}
