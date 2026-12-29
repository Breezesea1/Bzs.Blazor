using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

/// <summary>Decorates a target region with a controlled pointer- or keyboard-invoked command menu.</summary>
public sealed partial class BzsContextMenu : BzsComponentBase, IBzsMenuOwner, IAsyncDisposable
{
    internal const string KeyboardModulePath = "./_content/Bzs.Blazor/Components/Menu/BzsContextMenu.razor.js";
    private const int TypeaheadResetMilliseconds = 700;
    private readonly string _targetId = $"bzs-context-menu-target-{Guid.NewGuid():N}";
    private readonly string _menuId = $"bzs-context-menu-list-{Guid.NewGuid():N}";
    private readonly BzsMenuState _menuState = new();
    private ElementReference _rootElement;
    private ElementReference _targetElement;
    private BzsAnchoredOverlaySession _overlaySession = default!;
    private BzsJsModule _keyboardModule = default!;
    private bool _keyboardAttached;
    private bool _lastOpen;
    private bool _focusPending;
    private double? _clientX;
    private double? _clientY;
    private bool _invocationOpenRequestPending;
    private long _invocationOpenRequestVersion;
    private long _activeInvocationOpenRequestVersion;
    private long _closedInvocationOpenRequestVersion;
    private string _typeahead = string.Empty;
    private DateTimeOffset _lastTypeaheadAt;
    private bool _disposed;

    /// <summary>Gets or sets the controlled open state.</summary>
    [Parameter]
    public bool Open { get; set; }

    /// <summary>Gets or sets the callback used to request an open-state change.</summary>
    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Gets or sets whether context-menu invocation is unavailable.</summary>
    [Parameter]
    public bool Disabled { get; set; }

    /// <summary>Gets or sets an accessible name for the target wrapper.</summary>
    [Parameter]
    public string? TargetAccessibleName { get; set; }

    /// <summary>Gets or sets the accessible name of the command menu.</summary>
    [Parameter]
    public string? AccessibleName { get; set; }

    /// <summary>Gets or sets the decorated target region.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? TargetContent { get; set; }

    /// <summary>Gets or sets the composed menu items.</summary>
    [Parameter, EditorRequired]
    public RenderFragment? ChildContent { get; set; }

    internal Func<DateTimeOffset> GetUtcNow { get; set; } = static () => DateTimeOffset.UtcNow;

    private string? EffectiveTargetAccessibleName => Normalize(TargetAccessibleName);
    private string? EffectiveAccessibleName => Normalize(AccessibleName);
    private string? MenuLabelledBy => EffectiveAccessibleName is null ? _targetId : null;

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildAttributes("bzs-context-menu"),
                StringComparer.OrdinalIgnoreCase)
            {
                ["data-bzs-context-menu"] = "true",
                ["data-bzs-anchored-keys"] = "context-menu",
                ["data-bzs-open"] = Open ? "true" : "false",
            };
            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _overlaySession = new BzsAnchoredOverlaySession(JS, HandleCloseRequestedAsync, LoggerFactory);
        _keyboardModule = new BzsJsModule(JS, KeyboardModulePath, LoggerFactory,
            new BzsJsModuleOptions(TreatObjectDisposedAsTransient: true));
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (TargetContent is null || ChildContent is null)
        {
            throw new InvalidOperationException("BzsContextMenu requires TargetContent and ChildContent.");
        }

        if (!Open && _invocationOpenRequestPending)
        {
            if (_activeInvocationOpenRequestVersion == 0)
            {
                ClearInvocationPoint();
            }
            else
            {
                _closedInvocationOpenRequestVersion = _activeInvocationOpenRequestVersion;
            }
        }

        if (!_lastOpen && Open)
        {
            _focusPending = true;
            _invocationOpenRequestPending = false;
            _closedInvocationOpenRequestVersion = 0;
        }
        else if (_lastOpen && !Open)
        {
            _typeahead = string.Empty;
            _menuState.ClearFocus();
            ClearInvocationPoint();
        }

        _lastOpen = Open;
        UpdateOverlayState();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await _overlaySession.AfterRenderAsync(_rootElement);
        if (!_disposed && !_keyboardAttached)
        {
            _keyboardAttached = await _keyboardModule.TryInvokeVoidAsync("attach", _targetElement);
        }

        if (_disposed)
        {
            return;
        }

        if (Open && _focusPending)
        {
            _focusPending = false;
            if (_menuState.SetBoundary(last: false) is { } item)
            {
                await RefreshItemsAsync();
                await item.FocusAsync();
            }
        }
    }

    private async Task HandleContextMenuAsync(MouseEventArgs args)
    {
        if (Disabled)
        {
            return;
        }

        // The keyboard adapter raises contextmenu with no mouse button or invocation point.
        _clientX = args.Button < 0 ? null : args.ClientX;
        _clientY = args.Button < 0 ? null : args.ClientY;
        _focusPending = true;
        if (Open)
        {
            _invocationOpenRequestPending = false;
            UpdateOverlayState();
            await InvokeAsync(StateHasChanged);
        }
        else
        {
            var requestVersion = ++_invocationOpenRequestVersion;
            _invocationOpenRequestPending = true;
            _activeInvocationOpenRequestVersion = requestVersion;
            try
            {
                await OpenChanged.InvokeAsync(true);
            }
            finally
            {
                if (_activeInvocationOpenRequestVersion == requestVersion)
                {
                    _activeInvocationOpenRequestVersion = 0;
                    if (_invocationOpenRequestPending
                        && _closedInvocationOpenRequestVersion == requestVersion
                        && !Open)
                    {
                        ClearInvocationPoint();
                    }
                }
            }
        }
    }

    void IBzsMenuOwner.RegisterOrUpdate(BzsMenuItem item) => _menuState.RegisterOrUpdate(item);

    void IBzsMenuOwner.Unregister(BzsMenuItem item) => _menuState.Unregister(item);

    int IBzsMenuOwner.GetTabIndex(BzsMenuItem item) => _menuState.GetTabIndex(item);

    Task IBzsMenuOwner.ActivateItemAsync(BzsMenuItem item) => Open
        ? _menuState.ActivateAsync(item, () => RequestCloseAsync(restoreFocus: true))
        : Task.CompletedTask;

    async Task IBzsMenuOwner.HandleItemKeyDownAsync(BzsMenuItem item, KeyboardEventArgs args)
    {
        if (!Open)
        {
            return;
        }

        BzsMenuItem? target = args.Key switch
        {
            "ArrowDown" => _menuState.Move(item, 1),
            "ArrowUp" => _menuState.Move(item, -1),
            "Home" => _menuState.SetBoundary(last: false),
            "End" => _menuState.SetBoundary(last: true),
            _ => null,
        };
        if (target is not null)
        {
            await RefreshItemsAsync();
            await target.FocusAsync();
            return;
        }

        if (args.Key == "Tab")
        {
            await RequestCloseAsync(restoreFocus: false);
        }
        else if (args.Key?.Length == 1 && !char.IsControl(args.Key[0]))
        {
            var now = GetUtcNow();
            _typeahead = now - _lastTypeaheadAt > TimeSpan.FromMilliseconds(TypeaheadResetMilliseconds)
                ? args.Key
                : _typeahead + args.Key;
            _lastTypeaheadAt = now;
            if (_menuState.FindTypeahead(item, _typeahead) is { } match)
            {
                await RefreshItemsAsync();
                await match.FocusAsync();
            }
        }
    }

    /// <summary>Requests closure after a browser-owned outside or Escape interaction.</summary>
    public Task CloseFromBrowserAsync(bool restoreFocus = false) =>
        _overlaySession.CloseFromBrowserAsync(restoreFocus);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        try
        {
            if (_keyboardModule.IsLoaded)
            {
                await _keyboardModule.TryInvokeVoidAsync("detach", _targetElement);
            }
        }
        finally
        {
            try
            {
                await _keyboardModule.DisposeAsync();
            }
            finally
            {
                await _overlaySession.DisposeAsync();
            }
        }
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private void ClearInvocationPoint()
    {
        _clientX = null;
        _clientY = null;
        _invocationOpenRequestPending = false;
        _closedInvocationOpenRequestVersion = 0;
    }

    private Task RefreshItemsAsync() =>
        Task.WhenAll(_menuState.Items.Select(static item => item.RefreshAsync()));

    private Task RequestCloseAsync(bool restoreFocus)
    {
        if (_disposed || !Open)
        {
            return Task.CompletedTask;
        }

        return _overlaySession.RequestCloseAsync(restoreFocus);
    }

    private Task HandleCloseRequestedAsync()
    {
        if (_disposed || !Open)
        {
            return Task.CompletedTask;
        }

        return InvokeAsync(async () =>
        {
            // Let document capture finish before an accepted close removes the event target.
            await Task.Yield();
            if (!_disposed && Open)
            {
                await OpenChanged.InvokeAsync(false);
            }
        });
    }

    private void UpdateOverlayState() => _overlaySession.SetDesiredState(
        Open,
        BzsPopoverPlacement.BottomStart,
        closeOnOutsideInteraction: true,
        closeOnEscape: true,
        _clientX is { } clientX && _clientY is { } clientY
            ? new BzsAnchoredOverlayInvocationPoint(clientX, clientY)
            : null);
}
