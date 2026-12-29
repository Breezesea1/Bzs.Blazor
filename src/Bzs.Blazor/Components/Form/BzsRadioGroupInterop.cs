namespace Bzs.Blazor;

internal sealed class BzsRadioGroupInterop(IJSRuntime js) : IAsyncDisposable
{
    private readonly BzsJsModule _module = new(js, "./_content/Bzs.Blazor/Components/Form/BzsRadioGroup.razor.js");
    private ElementReference _group;
    private Task<bool>? _pending;
    private bool _attached;
    private bool _disposed;

    internal async Task AttachAsync(ElementReference group)
    {
        if (_attached || _disposed || _pending is not null)
        {
            return;
        }

        _group = group;
        _pending = _module.TryInvokeVoidAsync("attach", group).AsTask();
        try
        {
            _attached = await _pending;
        }
        finally
        {
            _pending = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await using var module = _module;
        try
        {
            if (_pending is not null)
            {
                await _pending;
            }
        }
        finally
        {
            if (module.IsLoaded)
            {
                await module.TryInvokeVoidAsync("detach", _group);
            }
        }
    }
}
