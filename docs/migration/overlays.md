# Service dialogs and toasts

Render one `BzsOverlayHost` per interactive root that uses the overlay services.
Place it inside the Theme Scope that should supply the default appearance for
service dialogs and toasts. Commands use that scope wherever they are issued.

```razor
<BzsThemeProvider Mode="BzsThemeMode.Dark" Density="BzsDensity.Comfortable">
    @Body
    <BzsOverlayHost />
</BzsThemeProvider>
```

Set `Appearance` on `BzsDialogOptions` or `BzsToastOptions` for a contextual
command. Each override applies to that item and its content. Omitted settings
continue to follow the host, including changes made while the item is visible.

```csharp
var appearance = new BzsThemeOverrides { Density = BzsDensity.Compact };

var result = await dialogs.ShowAsync<EditSettingsDialog, bool>(
    options: new BzsDialogOptions { Title = "Edit settings", Appearance = appearance });

if (result.IsCompleted && result.Value)
{
    toasts.Show(new BzsToastOptions { Message = "Settings saved", Appearance = appearance });
}
```

Leave `Appearance` unset for a command that follows the entire host theme.
For overrides that emit runtime theme CSS, supply `CspNonce` on an enclosing
theme provider. Custom toast hosts can read the override from
`BzsToastSnapshot.Appearance`. The snapshot constructor still accepts its
existing arguments.

Controlled dialogs and drawers continue to take their open state and callbacks
from their owners. For dialog service commands, a missing host raises a
configuration error, a registered static host returns `Unavailable`, and
removing the host completes pending dialogs with `HostDisposed`. Registering
a duplicate host raises a configuration error. A replacement host in the same
service scope accepts new commands once interactive.

The toast service owns its queue and timers within the service scope. A toast
can be queued before a host mounts. While it remains active, it follows the
current host, including after navigation replaces the host in the same scope.
Disposing the toast service removes pending toasts with `ServiceDisposed`.
