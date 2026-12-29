using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

/// <summary>Renders a named native command button with a decorative icon.</summary>
public sealed partial class BzsIconButton : BzsComponentBase
{
    /// <summary>The decorative icon that represents the command.</summary>
    [Parameter, EditorRequired] public BzsIconData? Icon { get; set; }

    /// <summary>The accessible name of the command.</summary>
    [Parameter, EditorRequired] public string? AccessibleName { get; set; }

    /// <summary>The button treatment.</summary>
    [Parameter] public BzsButtonVariant Variant { get; set; } = BzsButtonVariant.Secondary;

    /// <summary>Optional semantic color.</summary>
    [Parameter] public BzsColor? Color { get; set; }

    /// <summary>The button and icon size relative to the active density.</summary>
    [Parameter] public BzsSize Size { get; set; } = BzsSize.Medium;

    /// <summary>The button geometry.</summary>
    [Parameter] public BzsShape? Shape { get; set; } = BzsShape.Circle;

    /// <summary>Optional local material.</summary>
    [Parameter] public BzsMaterial? Material { get; set; }

    /// <summary>Optional local density.</summary>
    [Parameter] public BzsDensity? Density { get; set; }

    /// <summary>Whether the command is unavailable.</summary>
    [Parameter] public bool Disabled { get; set; }

    /// <summary>The callback for an enabled activation.</summary>
    [Parameter] public EventCallback<MouseEventArgs> Click { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (Icon is null || string.IsNullOrWhiteSpace(AccessibleName))
        {
            throw new InvalidOperationException("BzsIconButton requires Icon and AccessibleName.");
        }
    }
}
