using System.Resources;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Draws a decorative ambient field, stars, or a text silhouette behind ordinary page content.</summary>
public sealed partial class BzsParticleSurface
{
    private const string ModulePath = "./_content/Bzs.Blazor.Effects/Components/Particles/BzsParticleSurface.razor.js";
    private static readonly ResourceManager Messages = new(
        "Bzs.Blazor.Effects.Components.Particles.ParticleMessages", typeof(BzsParticleSurface).Assembly);
    private ElementReference _element;
    private bool _activationFailed;

    [CascadingParameter] private BzsThemeContext? Theme { get; set; }
    [Inject] private IJSRuntime JavaScript { get; set; } = default!;

    /// <summary>Gets or sets the displayed particle pattern.</summary>
    [Parameter] public BzsParticlePresentation Presentation { get; set; }

    /// <summary>Gets or sets the text silhouette and its accessible HTML equivalent in the Text presentation.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>Gets or sets the requested particle count from 32 to 4,000, subject to the quality budget.</summary>
    [Parameter] public int Count { get; set; } = 900;

    /// <summary>Gets or sets the animation clock rate, from zero to four.</summary>
    [Parameter] public double Speed { get; set; } = 1;

    /// <summary>Gets or sets whether the particles move while motion is allowed.</summary>
    [Parameter] public bool Animate { get; set; } = true;

    /// <summary>Gets or sets the rendering quality and particle budget.</summary>
    [Parameter] public BzsEffectQuality Quality { get; set; } = BzsEffectQuality.Medium;

    /// <summary>Gets or sets the particle color in #RGB or #RRGGBB notation.</summary>
    [Parameter] public string Color { get; set; } = "#91e8f3";

    /// <summary>Gets or sets the background color in #RGB or #RRGGBB notation.</summary>
    [Parameter] public string BackgroundColor { get; set; } = "#10192b";

    /// <summary>Gets or sets an optional canvas ID for sharing rendered frames with another renderer.</summary>
    [Parameter] public string? CanvasId { get; set; }

    /// <summary>Gets or sets the foreground content, which is always rendered.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Gets or sets the alternative shown while graphics are unavailable or motion is off.</summary>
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
