using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Effects;

/// <summary>Decorates a card with optional attraction while keeping its content stationary.</summary>
public sealed partial class BzsEffectCard
{
    private static readonly BzsEffectPreset Magnet = new([new(BzsEffectKind.Attraction)]);

    /// <summary>Enables pointer attraction on this card.</summary>
    [Parameter] public bool Attraction { get; set; } = true;

    /// <summary>Visible card heading.</summary>
    [Parameter] public string? Title { get; set; }

    /// <summary>Additional content after the heading.</summary>
    [Parameter] public RenderFragment? HeaderContent { get; set; }

    /// <summary>Card body.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Footer commands.</summary>
    [Parameter] public RenderFragment? Actions { get; set; }
}
