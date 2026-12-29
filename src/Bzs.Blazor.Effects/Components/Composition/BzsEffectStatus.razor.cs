using System.Globalization;
using System.Resources;
using Bzs.Blazor.Effects.Components.Composition;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Effects;

/// <summary>The current meaningful state of an activity effect.</summary>
public enum BzsEffectStatusKind
{
    /// <summary>Work is being prepared or considered.</summary>
    Thinking,

    /// <summary>Work is loading.</summary>
    Loading,

    /// <summary>Voice activity reported by the application.</summary>
    VoiceActivity,

    /// <summary>Work completed successfully.</summary>
    Success,

    /// <summary>Work ended in failure.</summary>
    Failure,
}

/// <summary>Displays an activity or outcome with visible text in a persistent live region.</summary>
public sealed partial class BzsEffectStatus
{
    private const int MaximumBars = 24;
    private static readonly ResourceManager Resources = new(typeof(BzsEffectStatusResources));
    private static readonly double[] QuietSamples = [0.12, 0.1, 0.15, 0.1, 0.12];
    private WaveBar[] _bars = [];

    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>The state to communicate to the user.</summary>
    [Parameter] public BzsEffectStatusKind State { get; set; }

    /// <summary>Visible status text. Falls back to a localized default for the state.</summary>
    [Parameter] public string? Text { get; set; }

    /// <summary>Optional normalized voice samples. The waveform shows the magnitude of each sample.</summary>
    [Parameter] public IReadOnlyList<double>? Samples { get; set; }

    /// <summary>Whether to show the decorative illustration alongside the text.</summary>
    [Parameter] public bool Enabled { get; set; } = true;

    /// <summary>Attributes for the status element.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private bool MotionOff => Theme?.Motion == BzsMotion.Off;
    private string StatusText => string.IsNullOrWhiteSpace(Text)
        ? Resources.GetString(State.ToString(), CultureInfo.CurrentUICulture) ?? State.ToString()
        : Text;

    private string RootClass => AdditionalAttributes?.TryGetValue("class", out var value) is true
        ? $"bzs-effect-status {value}"
        : "bzs-effect-status";

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (!Enum.IsDefined(State))
        {
            throw new ArgumentOutOfRangeException(nameof(State), State, "Unknown activity state.");
        }

        _bars = Enabled && State is BzsEffectStatusKind.VoiceActivity
            ? BuildWaveform(Samples is { Count: > 0 } samples ? samples : QuietSamples)
            : [];
    }

    private static WaveBar[] BuildWaveform(IReadOnlyList<double> samples)
    {
        var count = Math.Min(samples.Count, MaximumBars);
        var bars = new WaveBar[count];
        var pitch = 38d / count;
        for (var index = 0; index < count; index++)
        {
            var start = (int)((long)index * samples.Count / count);
            var end = (int)(((long)index + 1) * samples.Count / count);
            var peak = 0d;
            for (var sampleIndex = start; sampleIndex < end; sampleIndex++)
            {
                var sample = samples[sampleIndex];
                if (double.IsFinite(sample))
                {
                    peak = Math.Max(peak, Math.Min(1, Math.Abs(sample)));
                }
            }

            var height = 2 + peak * 16;
            bars[index] = new(
                Invariant(1 + index * pitch),
                Invariant((20 - height) / 2),
                Invariant(pitch * 0.62),
                Invariant(height));
        }

        return bars;
    }

    private static string Invariant(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private readonly record struct WaveBar(string X, string Y, string Width, string Height);
}
