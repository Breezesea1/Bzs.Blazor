using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Visual treatments for readable text and formatted numbers.</summary>
public enum BzsEffectTextTreatment
{
    /// <summary>Reveal one grapheme at a time.</summary>
    Reveal,

    /// <summary>Separate the graphemes briefly before reassembling the text.</summary>
    Disassemble,

    /// <summary>Reveal graphemes with discrete typing steps.</summary>
    Type,

    /// <summary>Move a gradient through the text.</summary>
    Gradient,

    /// <summary>Bring the text into focus.</summary>
    Blur,

    /// <summary>Roll the previous and current formatted values through a text window.</summary>
    Roll,
}

/// <summary>Renders complete text with an optional, assistive-technology-hidden animation.</summary>
public sealed partial class BzsEffectText
{
    private ElementReference _element;
    private bool _activated;
    private bool _activating;

    [Inject] private IJSRuntime JavaScript { get; set; } = default!;
    [Inject] private ILogger<BzsEffectText> Logger { get; set; } = default!;
    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>Applies this treatment to the complete display text.</summary>
    [Parameter] public BzsEffectTextTreatment Treatment { get; set; }

    /// <summary>The display text when <see cref="Value"/> is absent.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>A number to format as the display text.</summary>
    [Parameter] public decimal? Value { get; set; }

    /// <summary>A .NET numeric format string for <see cref="Value"/>.</summary>
    [Parameter] public string? Format { get; set; }

    /// <summary>Numeric formatting culture. Defaults to the current culture.</summary>
    [Parameter] public CultureInfo? Culture { get; set; }

    /// <summary>Length of the text treatment in milliseconds.</summary>
    [Parameter] public int DurationMs { get; set; } = 460;

    /// <summary>Whether the treatment is enabled.</summary>
    [Parameter] public bool Enabled { get; set; } = true;

    /// <summary>Attributes for the text container.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private string? FormattedText => Value?.ToString(Format, Culture ?? CultureInfo.CurrentCulture) ?? Text;
    private int EffectiveDuration => Math.Clamp(DurationMs, 0, 60_000);
    private bool MotionOff => Theme?.Motion == BzsMotion.Off;

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_activated || _activating || !Enabled || EffectiveDuration == 0 || MotionOff)
        {
            return;
        }

        _activating = true;
        try
        {
            await using var module = await JavaScript.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Bzs.Blazor.Effects/Components/Composition/BzsEffectText.razor.js");
            await module.InvokeVoidAsync("activate", _element);
            _activated = true;
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Could not activate BzsEffectText.");
        }
        finally
        {
            _activating = false;
        }
    }
}
