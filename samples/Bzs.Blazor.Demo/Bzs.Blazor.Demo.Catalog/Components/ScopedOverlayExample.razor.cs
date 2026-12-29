using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Demo.Client.Components;

public sealed partial class ScopedOverlayExample
{
    private const int SwitchDelaySeconds = 4;
    private readonly CancellationTokenSource _lifetime = new();
    private string _pageWorkspace = "studio";
    private string _localWorkspace = "studio";
    private DateOnly? _reviewDate;
    private bool _useLightAppearance;
    private bool _switchPending;

    [Parameter] public bool IsInteractive { get; set; }

    private static IReadOnlyList<BzsSelectOption<string>> WorkspaceOptions =>
    [
        new("studio", ScopedOverlayCopy.Studio),
        new("library", ScopedOverlayCopy.Library),
        new("workshop", ScopedOverlayCopy.Workshop),
    ];

    private string AppearanceStatus => _switchPending
        ? ScopedOverlayCopy.SwitchPending
        : _useLightAppearance ? ScopedOverlayCopy.LightAppearance : ScopedOverlayCopy.DarkAppearance;

    private async Task SwitchAppearanceAsync()
    {
        if (_switchPending)
        {
            return;
        }

        _switchPending = true;
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(SwitchDelaySeconds), _lifetime.Token);
            _useLightAppearance = !_useLightAppearance;
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        finally
        {
            _switchPending = false;
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
