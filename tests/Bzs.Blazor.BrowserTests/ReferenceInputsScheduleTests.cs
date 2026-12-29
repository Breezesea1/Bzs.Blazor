using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceInputsTests
{
    [Fact]
    public async Task DateInputPicksADayByKeyboardAndCanExposeClear()
    {
        var (preview, setting) = await OpenExampleAsync("date-input", "Date input", "Allow clearing the date");
        var date = Named(preview, AriaRole.Combobox, "Dispatch date");
        var calendar = Named(preview, AriaRole.Dialog, "Choose a date");
        var day = Named(calendar, AriaRole.Gridcell, "Wednesday, June 10, 2026");
        await date.PressAsync("ArrowDown");
        await Expect(day).ToBeFocusedAsync();
        await Expect(Named(calendar, AriaRole.Button, "Clear")).ToHaveCountAsync(0);
        await day.PressAsync("ArrowRight");
        var nextDay = Named(calendar, AriaRole.Gridcell, "Thursday, June 11, 2026");
        await Expect(nextDay).ToBeFocusedAsync();
        await nextDay.PressAsync("Enter");
        await Expect(Result(preview, "Dispatch date · 2026-06-11")).ToBeVisibleAsync();
        await Expect(date).ToBeFocusedAsync();

        await setting.ClickAsync();
        await date.PressAsync("ArrowDown");
        await Named(calendar, AriaRole.Button, "Clear").ClickAsync();
        await Expect(Result(preview, "Dispatch date · No date selected")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DateRangeCanConstrainTheEarliestDate()
    {
        var (preview, setting) = await OpenExampleAsync("date-range-input", "Date range input", "Exclude dates before June 10");
        var start = Named(preview, AriaRole.Combobox, "Start date");
        var end = Named(preview, AriaRole.Combobox, "End date");
        await end.FillAsync("6/20/2026");
        await end.PressAsync("Tab");
        await Expect(Result(preview, "Booking window · 2026-06-12 – 2026-06-20")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await start.FillAsync("6/9/2026");
        await start.PressAsync("Tab");
        await Expect(start).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(Result(preview, "Booking window · 2026-06-12 – 2026-06-20")).ToBeVisibleAsync();
        await start.FillAsync("6/10/2026");
        await start.PressAsync("Tab");
        await Expect(Result(preview, "Booking window · 2026-06-10 – 2026-06-20")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DateTimeInputCombinesItsPartsAndCanBeLocked()
    {
        var (preview, setting) = await OpenExampleAsync("date-time-input", "Date and time input", "Disable editing");
        var date = Named(preview, AriaRole.Combobox, "Date");
        var time = Named(preview, AriaRole.Textbox, "Time");
        await date.FillAsync("6/15/2026");
        await date.PressAsync("Tab");
        await time.FillAsync("4:20 PM");
        await time.PressAsync("Tab");
        await Expect(Result(preview, "Appointment · 2026-06-15 16:20")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(date).ToBeDisabledAsync();
        await Expect(time).ToBeDisabledAsync();
        await Expect(Result(preview, "Appointment · 2026-06-15 16:20")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task TimeInputChangesClockFormatWithoutChangingTheTime()
    {
        var (preview, setting) = await OpenExampleAsync("time-input", "Time input", "Use a 24-hour clock");
        var reminder = Named(preview, AriaRole.Textbox, "Reminder time");
        await Expect(reminder).ToHaveValueAsync(new Regex("^2:30[ \u202F]PM$"));
        await reminder.FillAsync("4:20 PM");
        await reminder.PressAsync("Tab");
        await Expect(Result(preview, "Reminder time · 16:20")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(reminder).ToHaveValueAsync("16:20");
        await reminder.FillAsync("18:05");
        await reminder.PressAsync("Tab");
        await Expect(Result(preview, "Reminder time · 18:05")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task SliderUsesTheChosenKeyboardIncrement()
    {
        var (preview, setting) = await OpenExampleAsync("slider", "Slider", "Adjust in ten-point steps");
        var slider = Named(preview, AriaRole.Slider, "Volume");
        await slider.PressAsync("Home");
        await slider.PressAsync("ArrowRight");
        await Expect(Result(preview, "Volume · 5%")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(slider).ToHaveAttributeAsync("step", "10");
        await slider.PressAsync("Home");
        await slider.PressAsync("ArrowRight");
        await Expect(Result(preview, "Volume · 10%")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task RangeSliderChangesBothEndpointsUsingTheSelectedStep()
    {
        var (preview, setting) = await OpenExampleAsync("range-slider", "Range slider", "Use ten-degree steps");
        var lower = Named(preview, AriaRole.Slider, "Lower value");
        var upper = Named(preview, AriaRole.Slider, "Upper value");
        await lower.PressAsync("ArrowRight");
        await Expect(Result(preview, "Temperature band · 25–80 °C")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(upper).ToHaveAttributeAsync("step", "10");
        await Expect(Result(preview, "Temperature band · 30–80 °C")).ToBeVisibleAsync();
        await upper.PressAsync("ArrowLeft");
        await Expect(Result(preview, "Temperature band · 30–70 °C")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task ColorPickerCanSwitchPalettesAndApplyASwatch()
    {
        var (preview, setting) = await OpenExampleAsync("color-picker", "Colour picker", "Use a warm palette");
        var trigger = Named(preview, AriaRole.Button, "Accent colour");
        var panel = Named(preview, AriaRole.Dialog, "Choose a colour");
        await trigger.PressAsync("Enter");
        await Named(panel, AriaRole.Button, "Ocean").ClickAsync();
        await Named(panel, AriaRole.Button, "Apply colour").PressAsync("Enter");
        await Expect(Result(preview, "Accent colour · #2864C8")).ToBeVisibleAsync();
        await Expect(trigger).ToBeFocusedAsync();

        await setting.ClickAsync();
        await trigger.PressAsync("Enter");
        await Expect(Named(panel, AriaRole.Button, "Ocean")).ToHaveCountAsync(0);
        await Named(panel, AriaRole.Button, "Amber").ClickAsync();
        await Named(panel, AriaRole.Button, "Apply colour").ClickAsync();
        await Expect(Result(preview, "Accent colour · #B65B1A")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task FileUploadCanSelectSeveralAttachments()
    {
        var (preview, setting) = await OpenExampleAsync("file-upload", "File upload", "Allow several files");
        var input = preview.GetByLabel("Attachments", new() { Exact = true });
        var agenda = new FilePayload { Name = "agenda.txt", MimeType = "text/plain", Buffer = "agenda"u8.ToArray() };
        var notes = new FilePayload { Name = "notes.txt", MimeType = "text/plain", Buffer = "notes"u8.ToArray() };
        await Expect(input).Not.ToHaveAttributeAsync("multiple", "");
        await input.SetInputFilesAsync(agenda);
        await Expect(Result(preview, "Files selected · 1")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(setting).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(input).ToHaveJSPropertyAsync("multiple", true);
        await input.SetInputFilesAsync([agenda, notes]);
        await Expect(Result(preview, "Files selected · 2")).ToBeVisibleAsync();
        await Named(preview, AriaRole.Button, "Remove: agenda.txt").PressAsync("Enter");
        await Expect(Result(preview, "Files selected · 1")).ToBeVisibleAsync();
    }

    [Fact]
    public async Task DropZoneSupportsDroppingAndAKeyboardFilePicker()
    {
        var (preview, setting) = await OpenExampleAsync("drop-zone", "Drop zone", "Accept images");
        var zone = Named(preview, AriaRole.Group, "Drop a document");
        var input = zone.GetByLabel("Choose a file", new() { Exact = true });
        await Expect(zone).ToHaveAccessibleDescriptionAsync("Drop a text file here or choose one with the file picker.");
        await EntryFileBrowserTests.DropAsync(zone, "agenda.txt");
        await Expect(Result(preview, "Selected file · agenda.txt")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(zone).ToHaveAccessibleDescriptionAsync("Drop a PNG image here or choose one with the file picker.");
        var fileChooser = await Page.RunAndWaitForFileChooserAsync(() => input.PressAsync("Enter"));
        await fileChooser.SetFilesAsync(new FilePayload { Name = "sketch.png", MimeType = "image/png", Buffer = [1] });
        await Expect(Result(preview, "Selected file · sketch.png")).ToBeVisibleAsync();
    }
}
