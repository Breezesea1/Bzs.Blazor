using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

/// <summary>Pairs a native primary command with an independently operable alternatives menu.</summary>
public sealed partial class BzsSplitButton : BzsComponentBase
{
    /// <summary>The visible label and optional decorative content of the primary command.</summary>
    [Parameter, EditorRequired] public RenderFragment? PrimaryContent { get; set; }

    /// <summary>An explicit name for the primary command, for example when it is icon-only.</summary>
    [Parameter] public string? PrimaryAccessibleName { get; set; }

    /// <summary>The callback for primary activation.</summary>
    [Parameter] public EventCallback<MouseEventArgs> PrimaryClick { get; set; }

    /// <summary>The accessible name of the chevron trigger and its menu.</summary>
    [Parameter, EditorRequired] public string? MenuAccessibleName { get; set; }

    /// <summary>The menu's alternative commands, composed from <see cref="BzsMenuItem" />.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    /// <summary>The controlled open state of the alternatives menu.</summary>
    [Parameter] public bool Open { get; set; }

    /// <summary>Requests a change to the alternatives menu's open state.</summary>
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Disables the primary command.</summary>
    [Parameter] public bool PrimaryDisabled { get; set; }

    /// <summary>Disables the alternatives trigger.</summary>
    [Parameter] public bool MenuDisabled { get; set; }

    /// <summary>The shared button treatment for both segments.</summary>
    [Parameter] public BzsButtonVariant Variant { get; set; } = BzsButtonVariant.Primary;

    /// <summary>The optional semantic color of both segments.</summary>
    [Parameter] public BzsColor? Color { get; set; }

    /// <summary>The relative size of both segments.</summary>
    [Parameter] public BzsSize Size { get; set; } = BzsSize.Medium;

    /// <summary>The preferred logical placement of the alternatives menu.</summary>
    [Parameter] public BzsPopoverPlacement Placement { get; set; } = BzsPopoverPlacement.BottomEnd;

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-split-button");

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (PrimaryContent is null || ChildContent is null || string.IsNullOrWhiteSpace(MenuAccessibleName))
        {
            throw new InvalidOperationException("BzsSplitButton requires PrimaryContent, MenuAccessibleName, and ChildContent.");
        }
    }
}
