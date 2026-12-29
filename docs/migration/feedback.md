# Migrating status and feedback from 0.7.0

| Previous setting | Replacement |
| --- | --- |
| `BzsAvatarSize.Small`, `Medium`, `Large` | `BzsSize.Small`, `Medium`, `Large` |
| `BzsSkeletonSize.Small`, `Medium`, `Large` | `BzsSize.Small`, `Medium`, `Large` |
| `BzsMessageSeverity.Information`, `Success`, `Warning`, `Error` | The matching `BzsSeverity` members on `BzsMessage` and `BzsBadge` |
| `BzsToastSeverity.Information`, `Success`, `Warning`, `Error` | The matching `BzsSeverity` members on `BzsToastOptions` and `BzsToastSnapshot` |

Translate saved sizes by name. If you stored the old integer values, translate
`0`, `1` and `2` to `Small`, `Medium` and `Large` before using the new enum.
Both size parameters also accept `ExtraSmall` and `ExtraLarge`. The old severity
ordinals `0` through `3` correspond to `Information`, `Success`, `Warning` and
`Error`. Save names for new settings.

Use the same size on an avatar and its circular placeholder within the same
Theme Scope. Compact sizes are 24, 30, 36, 42 and 48 CSS pixels at the default
text scale. Comfortable sizes add 8 pixels. When replacing a rectangle or a
line of text, the containing layout can reserve space for the expected content.

```razor
<BzsAvatar Size="BzsSize.ExtraLarge" Initials="AL" AccessibleName="Ada Lovelace" />
<BzsBadge Severity="BzsSeverity.Success">Approved</BzsBadge>
<BzsButton Variant="BzsButtonVariant.Outline" Color="BzsColor.Error">Remove draft</BzsButton>
<BzsProgress Label="Publishing report" Value="@percent" />
```

Use a null `Value` for indeterminate progress. The progress bar keeps its
accessible label and omits its current numeric value until the application
supplies one. Keep long-running operations and their state in the application.

## Notification history

Add `<BzsNotificationCenter />` beside the application's normal `BzsOverlayHost`
in the same interactive service scope. Keep publishing through
`IBzsToastService.Show`. The built-in `BzsToastService` also implements
`IBzsNotificationHistory` for applications that provide their own history UI.
Custom toast services used with the centre implement both interfaces.

Each call to `Show` creates one identity and one unread history entry by default.
The most recent 50 entries are kept per service scope. Configure
`BzsToastServiceOptions.MaximumHistoryEntries` to change the limit or set it to
zero to disable history. Set `BzsToastOptions.KeepInHistory = false` to omit an
individual notification. The list is in memory and is cleared when the service
scope ends.

Marking a notification as read changes its unread count and keeps the message.
Toast timeout, toast close, replacement and queue overflow remove the active
toast. Its history entry stays available. A host removal releases its hover
and focus pauses, allowing timed toasts to expire. Active toasts can still
appear in a replacement host in the same service scope. Dismissing
from the centre removes the entry and closes its toast if it is still active.
Removing a retained entry after its toast has closed emits no further toast
dismissal. A new call to `Show` receives a new identity even when it replaces
an active toast with the same group or duplicate key.

## Task feedback

Bind `BzsTaskStatus.State` and `Message` to the operation's accepted state.
For failure, give `RetryRequested` the application's retry handler and use
`RetryText` to name the action. Keep the input model in the application and
guard the start command while work is pending. Put the next action in
`ResultContent`. Starting and retrying use the same application operation.

```razor
<BzsTaskStatus State="@state" Message="@statusMessage"
               RetryText="Retry publishing" RetryRequested="PublishAsync">
    <ResultContent>
        <a href="/reports/latest">View published report</a>
    </ResultContent>
</BzsTaskStatus>
```
