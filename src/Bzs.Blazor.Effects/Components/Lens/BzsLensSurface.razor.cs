using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Draws a decorative lens treatment over a local canvas while retaining ordinary foreground content.</summary>
public sealed partial class BzsLensSurface
{
    private const string ModulePath = "./_content/Bzs.Blazor.Effects/Components/Lens/BzsLensSurface.razor.js";
    private ElementReference _element;
    private bool _activationFailed;

    [CascadingParameter] private BzsThemeContext? Theme { get; set; }
    [Inject] private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>Gets or sets the ID of a local canvas that publishes <c>bzs-optical-frame</c> after drawing.</summary>
    [Parameter] public string? SourceCanvasId { get; set; }

    /// <summary>Gets or sets the optical treatment.</summary>
    [Parameter] public BzsLensTreatment Treatment { get; set; }

    /// <summary>Gets or sets the effect strength, from zero to one.</summary>
    [Parameter] public double Strength { get; set; } = .7;

    /// <summary>Gets or sets the light position from the left (zero) to the right (one).</summary>
    [Parameter] public double LightX { get; set; } = .3;

    /// <summary>Gets or sets the light position from the top (zero) to the bottom (one).</summary>
    [Parameter] public double LightY { get; set; } = .25;

    /// <summary>Gets or sets whether the lens highlight and ripples advance while motion is allowed.</summary>
    [Parameter] public bool Animate { get; set; } = true;

    /// <summary>Gets or sets the rendering quality budget.</summary>
    [Parameter] public BzsEffectQuality Quality { get; set; } = BzsEffectQuality.Medium;

    /// <summary>Gets or sets the foreground content, which stays interactive through source and graphics changes.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Gets or sets the alternative shown when the lens is unavailable or motion is off.</summary>
    [Parameter] public RenderFragment? FallbackContent { get; set; }

    /// <summary>Gets or sets additional attributes applied to the surface element.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            await using var module = await JavaScript.InvokeAsync<IJSObjectReference>("import", ModulePath);
            await module.InvokeVoidAsync("activate", _element);
        }
        catch (Exception error) when (error is JSDisconnectedException or OperationCanceledException)
        {
            // The browser may remove the surface while its module is loading.
        }
        catch (JSException)
        {
            _activationFailed = true;
            StateHasChanged();
        }
    }
}
