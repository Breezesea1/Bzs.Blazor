namespace Bzs.Blazor;

/// <summary>An action displayed by a <see cref="BzsDock"/>.</summary>
/// <param name="Id">Stable action id.</param>
/// <param name="Label">Visible and accessible label.</param>
/// <param name="Icon">Optional decorative icon.</param>
/// <param name="Disabled">Whether this action is unavailable.</param>
/// <param name="Shortcut">Accessible keyboard shortcut description using aria-keyshortcuts syntax.</param>
/// <param name="Controls">Optional id or space-separated ids of the surfaces the action controls.</param>
public sealed record BzsDockAction(
    string Id, string Label, BzsIconData? Icon = null, bool Disabled = false, string? Shortcut = null, string? Controls = null);
