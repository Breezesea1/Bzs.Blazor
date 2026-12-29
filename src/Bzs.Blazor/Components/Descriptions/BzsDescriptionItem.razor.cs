using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Presents a label and its associated value within <see cref="BzsDescriptions"/>.</summary>
public sealed partial class BzsDescriptionItem : BzsComponentBase
{
    [Inject] private IStringLocalizer<BzsRecordDisplayResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the visible description label.</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;

    /// <summary>Gets or sets the value text. An absent or blank value displays a localized fallback.</summary>
    [Parameter] public string? Value { get; set; }

    /// <summary>Gets or sets the value markup. It takes precedence over <see cref="Value"/>.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
