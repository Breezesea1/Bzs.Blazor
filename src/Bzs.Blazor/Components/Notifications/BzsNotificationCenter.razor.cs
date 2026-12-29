using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Provides a keyboard-accessible notification history for the scoped toast service.</summary>
public sealed partial class BzsNotificationCenter : BzsComponentBase, IDisposable
{
    private IBzsNotificationHistory? _history;
    private IReadOnlyList<BzsNotificationSnapshot> _notifications = [];
    private ElementReference _summary;
    private bool _interactive;
    private bool _open;
    private bool _disposed;

    [Inject] private IBzsToastService ToastService { get; set; } = default!;
    [Inject] private IStringLocalizer<BzsFeedbackResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the title of the history and its opening button.</summary>
    [Parameter] public string? Title { get; set; }

    private string EffectiveTitle => string.IsNullOrWhiteSpace(Title) ? Localizer["HistoryTitle"].Value : Title.Trim();
    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-notification-center");
    private int UnreadCount => _notifications.Count(item => !item.IsRead);
    private string UnreadText => Localizer["HistoryUnreadCount", UnreadCount].Value;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _history = ToastService as IBzsNotificationHistory
            ?? throw new InvalidOperationException("BzsNotificationCenter requires the scoped toast service to implement IBzsNotificationHistory.");
        _history.HistoryChanged += OnHistoryChanged;
        _notifications = _history.History;
    }

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _interactive = true;
            StateHasChanged();
        }
    }

    private void OpenCenter() => _open = true;

    // The first render can display the dialog before its module has moved
    // focus. Handle Escape on the opener only for that interval.
    private EventCallback<KeyboardEventArgs> TriggerKeyDown => _open
        ? EventCallback.Factory.Create<KeyboardEventArgs>(this, CloseOnEscape)
        : default;

    private void CloseOnEscape(KeyboardEventArgs args)
    {
        if (args.Key == "Escape") _open = false;
    }

    private string SeverityLabel(BzsSeverity severity) => Localizer[severity switch
    {
        BzsSeverity.Information => "SeverityInformation",
        BzsSeverity.Success => "SeveritySuccess",
        BzsSeverity.Warning => "SeverityWarning",
        BzsSeverity.Error => "SeverityError",
        _ => throw new ArgumentOutOfRangeException(nameof(severity)),
    }].Value;

    private void MarkRead(BzsNotificationSnapshot item)
    {
        if (!item.IsRead)
        {
            _history!.MarkRead(item.Toast.Id);
        }
    }

    private async Task DismissAsync(BzsToastId id)
    {
        // Keep keyboard focus in the dialog when its focused list item is removed.
        await _summary.FocusAsync(preventScroll: true);
        _history!.DismissNotification(id);
    }

    private async void OnHistoryChanged(object? sender, EventArgs args)
    {
        if (_disposed)
        {
            return;
        }

        try
        {
            await InvokeAsync(() =>
            {
                if (!_disposed)
                {
                    _notifications = _history!.History;
                    StateHasChanged();
                }
            });
        }
        catch (Exception exception)
        {
            await DispatchExceptionAsync(exception);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _disposed = true;
        if (_history is not null)
        {
            _history.HistoryChanged -= OnHistoryChanged;
        }
    }
}
