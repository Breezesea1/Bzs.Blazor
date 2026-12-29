using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Displays a perspective cube with a locally generated or shared canvas texture.</summary>
public sealed partial class BzsTextureScene
{
    private ElementReference _element;
    private bool _activationFailed;

    [CascadingParameter] private BzsThemeContext? Theme { get; set; }
    [Inject] private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>Gets or sets the ID of a source canvas. The default is a locally generated texture.</summary>
    [Parameter] public string? TextureCanvasId { get; set; }

    /// <summary>Gets or sets the starting rotation about the horizontal axis, in degrees.</summary>
    [Parameter] public double RotationX { get; set; } = 18;

    /// <summary>Gets or sets the starting rotation about the vertical axis, in degrees.</summary>
    [Parameter] public double RotationY { get; set; } = 28;

    /// <summary>Gets or sets whether local dragging rotates the view.</summary>
    [Parameter] public bool Interactive { get; set; } = true;

    /// <summary>Gets or sets whether the built-in texture animates when motion is allowed.</summary>
    [Parameter] public bool Animate { get; set; } = true;

    /// <summary>Gets or sets the rendering quality budget.</summary>
    [Parameter] public BzsEffectQuality Quality { get; set; } = BzsEffectQuality.Medium;

    /// <summary>Gets or sets the foreground content, which is always rendered.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Gets or sets the alternative shown until a frame is available.</summary>
    [Parameter] public RenderFragment? FallbackContent { get; set; }

    /// <summary>Gets or sets attributes applied to the scene element.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !await GraphicsInterop.ActivateAsync(JavaScript, _element, nameof(BzsTextureScene)))
        {
            _activationFailed = true;
            StateHasChanged();
        }
    }
}
