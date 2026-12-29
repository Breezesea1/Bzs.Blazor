# Display a record

Compose `BzsDescriptions`, `BzsStatistic`, and `BzsTimeline` from the same record snapshot. Replace the snapshot in the consuming component when new data arrives.

```razor
@using System
@using Bzs.Blazor

<BzsDescriptions>
    <BzsDescriptionItem Label="Shipment" Value="@record.Id" />
    <BzsDescriptionItem Label="Destination" Value="@record.Destination" />
</BzsDescriptions>
<BzsStatistic Label="Weight" Value="@record.Weight" Format="N2" Unit="kg" />
<BzsTimeline Items="@record.Events" />

@code {
    private Shipment record = new("RX-204", null, 1234.5m,
        [new(new DateTimeOffset(2026, 3, 7, 9, 0, 0, TimeSpan.Zero), "Shipment created")]);

    private sealed record Shipment(string Id, string? Destination, decimal? Weight, BzsTimelineEntry[] Events);
}
```

`BzsDescriptions` renders a description list with one label and value group per `BzsDescriptionItem`. Use `Value` for text or `ChildContent` for markup such as a link. An absent or blank text value displays a localized “Not available” message.

`BzsStatistic` formats a nullable `decimal` using `CurrentCulture`. `Format` accepts standard or custom .NET numeric formats and defaults to general decimal formatting. `Unit` appears alongside a present value. A missing value shows “Not available”. Supply localized labels and units in the application.

`BzsTimeline` displays an ordered list. It sorts on the event instant from oldest to newest and preserves source order for events at the same instant. Each timestamp keeps its supplied offset and uses the current culture's short date and time unless you specify `DateFormat`. For histories across time zones, include `zzz` in the format or supply timestamps converted to the viewer's zone. An empty collection displays a localized “No events yet” message. The record remains readable in static rendering.
