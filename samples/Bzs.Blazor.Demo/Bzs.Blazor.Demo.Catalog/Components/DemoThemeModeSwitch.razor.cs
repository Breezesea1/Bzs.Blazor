using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Demo.Client.Components;

public partial class DemoThemeModeSwitch : ComponentBase, IAsyncDisposable
{
    private const int MaximumInitializationAttempts = 3;
    private static readonly BzsIconData LightIcon = new(
        "M16 12a4 4 0 1 1-8 0 4 4 0 1 1 8 0M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.5 1.5m11 11L19 19M5 19l1.5-1.5m11-11L19 5");
    private static readonly BzsIconData DarkIcon = new("M20.7 14.2A9 9 0 0 1 9.8 3.3 9 9 0 1 0 20.7 14.2Z");
    private static readonly BzsIconData SystemIcon = new("M5 4h14q2 0 2 2v9q0 2-2 2H5q-2 0-2-2V6q0-2 2-2ZM12 17v3M8 20h8");

    private DemoThemeModeSwitchInterop? _interop;
    private bool _disposed;
    private bool _initialized;
    private int _initializationAttempts;

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _initialized || _initializationAttempts >= MaximumInitializationAttempts)
        {
            return;
        }

        _initializationAttempts++;
        _interop ??= new DemoThemeModeSwitchInterop(JS);
        try
        {
            await _interop.InitializeAsync();
            _initialized = true;
        }
        catch (Exception exception) when (DemoJsInteropExceptions.IsTransientInitializationFailure(exception))
        {
        }

        if (!_disposed && !_initialized && _initializationAttempts < MaximumInitializationAttempts)
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_interop is not null)
        {
            try
            {
                await _interop.DisposeAsync();
            }
            catch (Exception exception) when (DemoJsInteropExceptions.IsTransientDisposalFailure(exception))
            {
            }
        }
    }
}
