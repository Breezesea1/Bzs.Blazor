using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Displays a decorative WebGL background beneath ordinary page content.</summary>
public sealed partial class BzsShaderSurface
{
    private ElementReference _element;
    private bool _activationFailed;

    [CascadingParameter] private BzsThemeContext? Theme { get; set; }
    [Inject] private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>Gets or sets the optional GLSL ES 3.00 fragment shader.</summary>
    [Parameter] public string? FragmentShader { get; set; }

    /// <summary>Gets or sets the built-in scene used when no fragment shader is supplied.</summary>
    [Parameter] public BzsShaderBackground Background { get; set; }

    /// <summary>Gets or sets the canvas ID for sharing rendered frames with another renderer.</summary>
    [Parameter] public string? CanvasId { get; set; }

    /// <summary>Gets or sets the primary sRGB color in #RGB or #RRGGBB notation.</summary>
    [Parameter] public string Color { get; set; } = "#3664c2";

    /// <summary>Gets or sets the secondary sRGB color in #RGB or #RRGGBB notation.</summary>
    [Parameter] public string SecondaryColor { get; set; } = "#8edbd4";

    /// <summary>Gets or sets the strength of the visual effect, from zero to one.</summary>
    [Parameter] public double Intensity { get; set; } = .7;

    /// <summary>Gets or sets the rate of the local animation clock, from zero to four.</summary>
    [Parameter] public double Speed { get; set; } = 1;

    /// <summary>Gets or sets whether the animation clock runs when motion is allowed.</summary>
    [Parameter] public bool Animate { get; set; } = true;

    /// <summary>Gets or sets the rendering quality budget.</summary>
    [Parameter] public BzsEffectQuality Quality { get; set; } = BzsEffectQuality.Medium;

    /// <summary>Gets or sets the foreground content, which is always rendered.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Gets or sets the alternative shown until a frame is available.</summary>
    [Parameter] public RenderFragment? FallbackContent { get; set; }

    /// <summary>Gets or sets attributes applied to the surface element.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender && !await GraphicsInterop.ActivateAsync(JavaScript, _element, nameof(BzsShaderSurface)))
        {
            _activationFailed = true;
            StateHasChanged();
        }
    }
}
