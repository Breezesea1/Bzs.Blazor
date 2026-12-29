using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;
using System.Globalization;

namespace Bzs.Blazor;

/// <summary>Displays a labelled number with an optional unit.</summary>
public sealed partial class BzsStatistic : BzsComponentBase
{
    [Inject] private IStringLocalizer<BzsRecordDisplayResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the visible name of the measure.</summary>
    [Parameter, EditorRequired] public string Label { get; set; } = string.Empty;

    /// <summary>Gets or sets the measure. Null displays a localized fallback.</summary>
    [Parameter] public decimal? Value { get; set; }

    /// <summary>Gets or sets the visible unit following the value. Supply business text in the active language.</summary>
    [Parameter] public string? Unit { get; set; }

    /// <summary>Gets or sets a .NET numeric format string, evaluated with the current culture.</summary>
    [Parameter] public string? Format { get; set; }
}
