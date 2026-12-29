using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Composes optional DOM effects around stable application content.</summary>
public sealed partial class BzsEffect : IAsyncDisposable
{
    private BzsEffectLayer[] _layers = [];
    private BzsEffectLayer[] _timedLayers = [];
    private ElementReference _runtime;
    private IJSObjectReference? _module;
    private DotNetObjectReference<Completion>? _completion;
    private bool _disposed;
    private bool _initializing;
    private bool _renderMotionOff;
    private bool _renderReverse;
    private long _sequenceRevision;
    private long _settingsRevision;
    private long _appliedSettings;
    private int _renderSequence;

    [Inject] private IJSRuntime JavaScript { get; set; } = default!;
    [Inject] private ILogger<BzsEffect> Logger { get; set; } = default!;
    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>The ordered effect layers to display.</summary>
    [Parameter] public BzsEffectPreset? Preset { get; set; }

    /// <summary>Whether to apply the preset.</summary>
    [Parameter] public bool Enabled { get; set; } = true;

    /// <summary>Change this value to replay the current timed layers.</summary>
    [Parameter] public int Sequence { get; set; }

    /// <summary>Reverse the entry direction and stagger order of the timed layers.</summary>
    [Parameter] public bool Reverse { get; set; }

    /// <summary>Reports the sequence value when its current timed layers finish naturally.</summary>
    [Parameter] public EventCallback<int> SequenceCompleted { get; set; }

    /// <summary>Application content that stays mounted during effect changes.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Attributes for the composition container.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    private bool MotionOff => Theme?.Motion == BzsMotion.Off;

    private string RootClass => AdditionalAttributes?.TryGetValue("class", out var value) is true
        ? $"bzs-effect {value}"
        : "bzs-effect";

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        var layers = Enabled && Preset?.Layers is { } configured
            ? configured.Where(layer => layer.Enabled).Select(Normalize).ToArray()
            : [];
        if (layers.Select(layer => layer.Kind).Distinct().Count() != layers.Length)
        {
            throw new ArgumentException("An effect preset can contain only one enabled layer of each kind.", nameof(Preset));
        }

        var timed = layers.Where(layer => IsTimed(layer.Kind)).ToArray();
        var replay = _renderSequence != Sequence || _renderReverse != Reverse || !_timedLayers.SequenceEqual(timed);
        if (replay)
        {
            _renderSequence = Sequence;
            _renderReverse = Reverse;
            _sequenceRevision++;
            _timedLayers = timed;
        }

        if (replay || _renderMotionOff != MotionOff || !_layers.SequenceEqual(layers))
        {
            _layers = layers;
            _renderMotionOff = MotionOff;
            _settingsRevision++;
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _initializing || _settingsRevision == _appliedSettings
            || (_module is null && _layers.Length == 0))
        {
            return;
        }

        _initializing = true;
        var settings = _settingsRevision;
        try
        {
            if (_module is null)
            {
                var imported = await JavaScript.InvokeAsync<IJSObjectReference>(
                    "import", "./_content/Bzs.Blazor.Effects/Components/Composition/BzsEffect.razor.js");
                if (_disposed)
                {
                    await imported.DisposeAsync();
                    return;
                }

                _module = imported;
                _completion = DotNetObjectReference.Create(new Completion(this));
            }

            await _module.InvokeVoidAsync("synchronize", _runtime, _completion);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Could not activate the BzsEffect composition.");
        }
        finally
        {
            _appliedSettings = settings;
            _initializing = false;
            if (!_disposed && settings != _settingsRevision)
            {
                await InvokeAsync(StateHasChanged);
            }
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _completion?.Dispose();
        if (_module is null)
        {
            return;
        }

        try
        {
            // The runtime element stops browser work on disconnect, including DOM removal.
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static bool IsTimed(BzsEffectKind kind) => kind is
        BzsEffectKind.Fade or BzsEffectKind.Slide or BzsEffectKind.Scale or BzsEffectKind.Spring
        or BzsEffectKind.Stagger or BzsEffectKind.Morph;

    private static bool HasDecoration(BzsEffectLayer layer) => layer.Kind is
        BzsEffectKind.Halo or BzsEffectKind.Morph or BzsEffectKind.TravelingBeam
        or BzsEffectKind.LuminousEdge or BzsEffectKind.GradientStroke or BzsEffectKind.Pulse
        or BzsEffectKind.Spotlight or BzsEffectKind.Attraction or BzsEffectKind.Trail
        or BzsEffectKind.Ripple or BzsEffectKind.FollowingLight or BzsEffectKind.Tilt;

    private static BzsEffectLayer Normalize(BzsEffectLayer layer)
    {
        if (!Enum.IsDefined(layer.Kind))
        {
            throw new ArgumentOutOfRangeException(nameof(layer), layer.Kind, "Unknown effect kind.");
        }

        return layer with
        {
            DurationMs = Math.Clamp(layer.DurationMs, 0, 60_000),
            DelayMs = Math.Clamp(layer.DelayMs, 0, 60_000),
            StaggerMs = Math.Clamp(layer.StaggerMs, 0, 60_000),
            Strength = double.IsFinite(layer.Strength) ? Math.Clamp(layer.Strength, 0, 1) : 1,
        };
    }

    private static string Invariant(double value) => value.ToString(CultureInfo.InvariantCulture);

    private sealed class Completion(BzsEffect owner)
    {
        [JSInvokable]
        public Task Finish(long revision) => owner.InvokeAsync(() =>
            !owner._disposed && !owner.MotionOff && revision == owner._sequenceRevision
                ? owner.SequenceCompleted.InvokeAsync(owner.Sequence)
                : Task.CompletedTask);
    }
}
