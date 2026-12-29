using Microsoft.Extensions.Logging;

namespace Bzs.Blazor;

/// <summary>Places a shared Optical Background behind a region of interactive content.</summary>
public sealed partial class BzsOpticalBackground : BzsComponentBase, IAsyncDisposable
{
    private const string ModulePath = "./_content/Bzs.Blazor/Components/Optics/BzsOpticalBackground.razor.js";
    private ElementReference _root;
    private ElementReference _background;
    private BzsJsModule? _module;
    private (string Kind, string Value, string? EndColor)? _requested;
    private int _revision;
    private bool _hasRequest = true;
    private bool _disposed;

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-optical-background");

    /// <summary>The background to display and refract. A null source relinquishes optical rendering.</summary>
    [Parameter] public BzsOpticalSource? Source { get; set; }

    /// <summary>Content and surfaces over the background.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var descriptor = Source?.Descriptor;
        if (_disposed || (_hasRequest && descriptor == _requested))
        {
            return;
        }

        var revision = ++_revision;
        _requested = descriptor;
        _hasRequest = true;
        _module ??= new(JS, ModulePath, LoggerFactory);
        try
        {
            var applied = await _module.TryInvokeVoidAsync(
                "setSource", _root, _background, revision, descriptor?.Kind, descriptor?.Value, descriptor?.EndColor);
            if (!applied && revision == _revision)
            {
                _hasRequest = false;
            }
        }
        catch (JSException exception)
        {
            if (revision == _revision)
            {
                _hasRequest = false;
            }
            LoggerFactory.CreateLogger<BzsOpticalBackground>().LogDebug(exception, "Optical background interop failed.");
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_module is not { } module)
        {
            return;
        }

        try
        {
            if (module.IsLoaded)
            {
                await module.TryInvokeVoidAsync("dispose", _root);
            }
        }
        finally
        {
            await module.DisposeAsync();
        }
    }
}
