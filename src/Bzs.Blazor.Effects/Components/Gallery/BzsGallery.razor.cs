using System.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Enhances a controlled carousel with a perspective display of adjacent items.</summary>
public sealed partial class BzsGallery
{
    private static readonly ResourceManager Messages = new(
        "Bzs.Blazor.Effects.Components.Gallery.GalleryMessages", typeof(BzsGallery).Assembly);
    private ElementReference _surface;
    private bool _mounted;
    private bool _activationFailed;
    private int _index;

    [Inject] private IJSRuntime JavaScript { get; set; } = default!;
    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>Gallery items with stable unique IDs and readable labels.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsCarouselItem> Items { get; set; } = [];

    /// <summary>Accepted item ID. Defaults to the first available item when missing.</summary>
    [Parameter] public string? CurrentId { get; set; }

    /// <summary>Requests an item by ID. The caller accepts the request by updating CurrentId.</summary>
    [Parameter] public EventCallback<string> CurrentIdChanged { get; set; }

    /// <summary>Name of the carousel region.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Foreground content for the active item in both rendering modes.</summary>
    [Parameter] public RenderFragment<BzsCarouselItem>? ItemContent { get; set; }

    /// <summary>Content for an empty gallery.</summary>
    [Parameter] public RenderFragment? EmptyContent { get; set; }

    /// <summary>Rendering budget for the perspective scene.</summary>
    [Parameter] public BzsEffectQuality Quality { get; set; } = BzsEffectQuality.Medium;

    /// <summary>Use the ordinary carousel without activating graphics when false.</summary>
    [Parameter] public bool EnableGraphics { get; set; } = true;

    private bool ShowScene => EnableGraphics && Items.Count > 0 && Theme?.Motion != BzsMotion.Off;

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Items);
        _index = 0;
        for (var index = 0; index < Items.Count; index++)
        {
            var item = Items[index];
            ArgumentNullException.ThrowIfNull(item);
            if (item.Id == CurrentId)
            {
                _index = index;
            }
        }

        if (!ShowScene)
        {
            _mounted = false;
            _activationFailed = false;
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!ShowScene || _mounted) return;

        _mounted = true;
        var surface = _surface;
        try
        {
            await using var module = await JavaScript.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Bzs.Blazor.Effects/Components/Gallery/BzsGallery.razor.js");
            await module.InvokeVoidAsync("activate", surface);
        }
        catch (Exception error) when (error is JSDisconnectedException or OperationCanceledException)
        {
            // Navigation interrupted activation.
        }
        catch (JSException)
        {
            if (ShowScene && surface.Equals(_surface))
            {
                _activationFailed = true;
                StateHasChanged();
            }
        }
    }
}
