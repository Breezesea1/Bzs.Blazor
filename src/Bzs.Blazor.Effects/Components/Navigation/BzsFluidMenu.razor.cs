using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Effects;

/// <summary>Chooses a destination from a menu with an optional fluid reveal.</summary>
public sealed partial class BzsFluidMenu
{
    private bool _open;

    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>Visible trigger and menu name.</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = "";

    /// <summary>Ordered destinations with unique ids.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsDockAction> Destinations { get; set; } = [];

    /// <summary>The destination accepted by the application.</summary>
    [Parameter] public string? Current { get; set; }

    /// <summary>Requests navigation to an available destination.</summary>
    [Parameter] public EventCallback<string> CurrentChanged { get; set; }

    /// <summary>Enables the opening animation.</summary>
    [Parameter] public bool Motion { get; set; } = true;

    private string TriggerLabel => Destinations.FirstOrDefault(item => item.Id == Current) is { } destination
        ? $"{Label} · {destination.Label}"
        : Label;

    private Task SelectAsync(BzsDockAction item) => item.Disabled || item.Id == Current
        ? Task.CompletedTask
        : CurrentChanged.InvokeAsync(item.Id);
}
