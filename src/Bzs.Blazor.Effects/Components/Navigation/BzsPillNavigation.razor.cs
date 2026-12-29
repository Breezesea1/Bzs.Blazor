using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Effects;

/// <summary>Displays a wrapping row of pill buttons for application destinations.</summary>
public sealed partial class BzsPillNavigation
{
    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>Names this navigation landmark.</summary>
    [Parameter, EditorRequired] public string AccessibleName { get; set; } = "";

    /// <summary>Ordered destinations with unique ids.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsDockAction> Destinations { get; set; } = [];

    /// <summary>The destination accepted by the application.</summary>
    [Parameter] public string? Current { get; set; }

    /// <summary>Requests navigation to an available destination.</summary>
    [Parameter] public EventCallback<string> CurrentChanged { get; set; }

    /// <summary>Allows the pill highlight to animate.</summary>
    [Parameter] public bool Motion { get; set; } = true;

    private bool Animated => Motion && Theme?.Motion != BzsMotion.Off;

    private Task SelectAsync(BzsDockAction destination) =>
        destination.Disabled || destination.Id == Current
            ? Task.CompletedTask
            : CurrentChanged.InvokeAsync(destination.Id);
}
