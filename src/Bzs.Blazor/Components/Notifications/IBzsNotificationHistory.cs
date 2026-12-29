namespace Bzs.Blazor;

/// <summary>Stores notification history within the same scope as the toast service.</summary>
public interface IBzsNotificationHistory
{
    /// <summary>Occurs when the retained entries or their read state change.</summary>
    event EventHandler<EventArgs>? HistoryChanged;

    /// <summary>Gets a stable snapshot of retained notifications, newest first.</summary>
    IReadOnlyList<BzsNotificationSnapshot> History { get; }

    /// <summary>Marks the retained notification as read and reports whether its read state changed.</summary>
    bool MarkRead(BzsToastId id);

    /// <summary>Removes a retained notification and dismisses its active toast, if present.</summary>
    /// <returns>Whether the notification was removed from the history.</returns>
    bool DismissNotification(BzsToastId id);
}

/// <summary>A retained notification and its read state.</summary>
/// <param name="Toast">The original toast content and identity.</param>
/// <param name="IsRead">Whether the notification was explicitly marked as read.</param>
public sealed record BzsNotificationSnapshot(BzsToastSnapshot Toast, bool IsRead);
