using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;
using System.Globalization;

namespace Bzs.Blazor;

/// <summary>Displays record events in chronological order, oldest first.</summary>
public sealed partial class BzsTimeline : BzsComponentBase
{
    [Inject] private IStringLocalizer<BzsRecordDisplayResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the events. Events at the same instant keep their input order.</summary>
    [Parameter] public IReadOnlyList<BzsTimelineEntry> Items { get; set; } = [];

    /// <summary>Gets or sets a .NET date and time format for the visible timestamp. Defaults to the culture's short date and time.</summary>
    [Parameter] public string DateFormat { get; set; } = "g";
}
