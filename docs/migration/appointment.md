# Appointment form scenario

Open `/scenarios/appointment` on either Demo Catalog host. Switch between Simplified Chinese and US English with the catalog language control. The scenario shows editable controls and a complete Razor component for the current language. Copy it into an interactive Blazor component in an application configured with `AddBzsBlazor()`.

1. Edit the appointment date or time and choose a named calendar colour. Apply the colour and check that focus returns to the picker. Choose a priority with the arrow keys or tap a star.
2. Set the follow-up start date after the end date. Enter `ME-x` as the demo booking code and submit. The date range has an associated error and the code field explains the missing positions. The time, applied colour, and priority stay editable with their current values.
3. Set an end date after the new start date and enter `ME-42`. Submit and verify that the accepted appointment appears with the selected dates, time, colour, priority, and code. Submitting the same accepted values again keeps the acceptance count at one.

The date and time controls report draft errors through the form's `EditContext`. `OnValidSubmit` runs after the form validates, and the handler reads the bound values. `BzsMaskedInput` inserts the separator for display and binds the two letters and two digits without the separator. The sample uses a fictional booking code and keeps the draft and result in component memory for the current visit.
