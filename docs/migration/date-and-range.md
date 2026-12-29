# Date, time, range, and colour entry

`BzsDateInput<TValue>` keeps its existing parameter names and supports `DateOnly`, `DateTime`, `DateTimeOffset`, and their nullable forms. It still edits only the date. For `DateTime`, a selected day uses midnight. For `DateTimeOffset`, it preserves the supplied offset when representable and uses UTC for an empty value or an out-of-bounds offset conversion. All date calendars use Gregorian dates with the selected culture's formatting, labels, and first day of the week.

Date edits raise `ValueChanged` as proposals. A consumer can decline by keeping its previous bound value. Malformed or unavailable dates remain in the field for correction and add an `EditContext` field message. Selecting an available day or restoring valid text clears the field error. Month and year Period Menus support arrows, Home, End, Page Up, Page Down, and prefix search. Month search accepts localized prefixes and the digits for the month. Escape closes the Period Menu, calendar, and containing dialog in that order and restores focus on each overlay's trigger.

```razor
<BzsDateInput Label="Review day" @bind-Value="reviewDay" Min="firstDay" />
<BzsTimeInput Label="Reminder" @bind-Value="reminder" />
<BzsDateTimeInput Label="Appointment" @bind-Value="appointment" />
<BzsDateRangeInput Label="Availability" @bind-Value="availability" Min="firstDay" />

@code {
    private DateOnly? reviewDay;
    private TimeOnly? reminder;
    private DateTime? appointment;
    private BzsDateRange? availability;
    private DateOnly firstDay = new(2026, 1, 1);
}
```

`BzsTimeInput` binds `TimeOnly?`. It displays the culture's short time format and accepts that format or the invariant `HH:mm` native format. For example, enter `2:35 PM` in en-US and `14:35` in zh-Hans. Time edits have minute precision. Escape discards a time draft and restores the supplied time. `BzsDateTimeInput` binds `DateTime?` with one date editor and one time editor. A date change preserves the supplied time, including seconds if present. An explicit time edit replaces the time at minute precision. Editing an existing value preserves `DateTime.Kind`, and a new value uses `DateTimeKind.Unspecified`. These controls perform no time-zone conversion.

`BzsDateRangeInput` binds an optional `BzsDateRange` with inclusive `Start` and `End` endpoints. Select each endpoint in its calendar or enter a date in its input. You can move between months with Page Up or Page Down or use the Period Menus. `Min` and `Max` apply to both endpoints. A reversed or incomplete draft is retained for correction and blocks valid form submission. The component proposes a range once both endpoints satisfy the bounds and ordering. In an optional combined or range field, clearing both parts proposes `null`. An application can make the field required with `Required` or validate its model through `EditForm`.

Static rendering supplies native `date`, `time`, and `datetime-local` inputs. A date range posts two native date values under `Name.Start` and `Name.End`. A static form handler validates the submitted precision, bounds, and endpoint ordering before accepting the value. The calendar and culture-formatted text editors are available after interactive rendering.

## Sliders and colour

```razor
<BzsSlider Label="Volume" Min="0" Max="100" Step="5" @bind-Value="volume" />
<BzsRangeSlider Label="Signal band" Min="0" Max="100" Step="5" @bind-Value="band" />
<BzsColorPicker Label="Brand colour" @bind-Value="colour" />

@code {
    private decimal volume = 50;
    private BzsSliderRange band = new(20, 80);
    private string? colour = "#2864C8";
}
```

Sliders use native keyboard, pointer, and touch operation. A value must lie between `Min` and `Max` on a `Step` increment from `Min`. The range presents two named sliders and clamps a crossed endpoint to the other endpoint. A parent that declines a proposal sees the supplied values restored. The two native range inputs post under `Name.Lower` and `Name.Upper`. Read-only and disabled controls suppress edits.

The colour picker accepts sRGB strings in `#RRGGBB` notation and proposes uppercase hex. Supply `Swatches` as named `BzsColorSwatch` values to replace the built-in palette. The swatches, 0–255 channel sliders, and hex field edit a temporary colour. Apply proposes the edited colour and restores focus to the trigger. Cancel and Escape discard the draft. The popup inherits the trigger's Theme Scope. A colour reaches the preview only after all six hexadecimal digits validate.
