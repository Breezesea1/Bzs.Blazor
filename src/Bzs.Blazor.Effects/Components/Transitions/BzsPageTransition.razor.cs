using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Plays a decorative effect when the application renders a newly accepted destination.</summary>
public sealed partial class BzsPageTransition : IAsyncDisposable
{
    private ElementReference _element;
    private Task<IJSObjectReference>? _module;
    private bool _disposed;
    private bool _hasDestination;
    private bool _navigated;
    private string? _previousDestination;

    [Inject] private IJSRuntime JavaScript { get; set; } = default!;
    [Inject] private ILogger<BzsPageTransition> Logger { get; set; } = default!;
    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>The identity of the destination that the application has already accepted.</summary>
    [Parameter, EditorRequired] public string? Destination { get; set; }

    /// <summary>The transition to play on the latest destination.</summary>
    [Parameter] public BzsPageTransitionKind Kind { get; set; }

    /// <summary>The duration in milliseconds, limited to 0 through 2000.</summary>
    [Parameter] public int DurationMs { get; set; } = 420;

    /// <summary>Whether motion is permitted by this instance.</summary>
    [Parameter] public bool Enabled { get; set; } = true;

    /// <summary>Whether to play and move focus on the first interactive render.</summary>
    [Parameter] public bool AnimateOnMount { get; set; }

    /// <summary>A selector for a focusable element within the accepted destination.</summary>
    [Parameter] public string? FocusSelector { get; set; }

    /// <summary>The accepted destination's content.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    /// <summary>Attributes applied to the transition container.</summary>
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        // The browser may still be importing the module when a navigation is
        // accepted. Its first observation must then enter the latest page.
        _navigated |= _hasDestination && _previousDestination != Destination;
        _previousDestination = Destination;
        _hasDestination = true;
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        try
        {
            _module = JavaScript.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Bzs.Blazor.Effects/Components/Transitions/BzsPageTransition.razor.js").AsTask();
            var module = await _module;
            if (!_disposed) await module.InvokeVoidAsync("activate", _element);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Could not activate BzsPageTransition.");
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        if (_module is null) return;
        try
        {
            var module = await _module;
            await module.DisposeAsync();
        }
        catch (Exception error) when (error is JSDisconnectedException or JSException or OperationCanceledException)
        {
        }
    }
}
