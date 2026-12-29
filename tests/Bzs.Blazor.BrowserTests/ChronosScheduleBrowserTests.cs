using System.Text.RegularExpressions;
using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ChronosScheduleBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task StaticScheduleHasNativeFieldsAndStablePostNames()
    {
        BeginBrowserGateTest();
        var page = await NewObservedPageAsync(new() { JavaScriptEnabled = false });
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        var form = page.GetByRole(AriaRole.Region, new() { Name = "Scheduling fields" });
        await form.GetByText("Edit a schedule", new() { Exact = true }).ClickAsync();
        var reminder = form.GetByLabel("Reminder time", new() { Exact = true });
        var appointment = form.GetByLabel("Appointment", new() { Exact = true });
        var start = form.GetByLabel("Start date", new() { Exact = true });
        var end = form.GetByLabel("End date", new() { Exact = true });
        await Expect(reminder).ToHaveAttributeAsync("type", "time");
        await Expect(reminder).ToHaveValueAsync("09:15");
        await Expect(appointment).ToHaveAttributeAsync("type", "datetime-local");
        await Expect(appointment).ToHaveValueAsync("2024-02-10T14:35");
        await Expect(start).ToHaveAttributeAsync("type", "date");
        await Expect(start).ToHaveAttributeAsync("name", "_model.Window.Start");
        await Expect(start).ToHaveValueAsync("2024-02-12");
        await Expect(end).ToHaveAttributeAsync("name", "_model.Window.End");
        await Expect(end).ToHaveValueAsync("2024-02-20");
    }

    [Theory]
    [InlineData(false, "10:25 AM", "4:20 PM")]
    [InlineData(true, "10:25", "16:20")]
    public async Task LocalizedTimeAndDateTimeSubmitTheIntendedValues(bool chinese, string newReminder, string newTime)
    {
        var initialReminder = new Regex(chinese ? "^09:15$" : "^9:15[ \u202F]AM$");
        var initialTime = new Regex(chinese ? "^14:35$" : "^2:35[ \u202F]PM$");
        BeginBrowserGateTest(chinese ? "zh-Hans" : "en-US");
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English));
        await Expect(Page.GetByText(chinese ? "交互运行时已就绪" : "Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var form = Page.GetByRole(AriaRole.Region, new() { Name = chinese ? "日程字段" : "Scheduling fields" });
        await form.GetByText(chinese ? "编辑日程" : "Edit a schedule", new() { Exact = true }).ClickAsync();
        var reminder = form.GetByRole(AriaRole.Textbox, new() { Name = chinese ? "提醒时间" : "Reminder time", Exact = true });
        var date = form.GetByRole(AriaRole.Combobox, new() { Name = chinese ? "日期" : "Date", Exact = true });
        var time = form.GetByRole(AriaRole.Textbox, new() { Name = chinese ? "时间" : "Time", Exact = true });
        var submit = form.GetByRole(AriaRole.Button, new() { Name = chinese ? "保存可用时段" : "Save availability" });
        await Expect(reminder).ToHaveValueAsync(initialReminder);
        await Expect(time).ToHaveValueAsync(initialTime);
        await reminder.FillAsync("10:");
        await reminder.PressAsync("Tab");
        await Expect(reminder).ToHaveAttributeAsync("aria-invalid", "true");
        await submit.ClickAsync();
        await Expect(form.GetByTestId("chronos-schedule-status")).ToHaveTextAsync(
            chinese ? "请修改日程字段。" : "Correct the scheduling fields.");
        await reminder.PressAsync("Escape");
        await Expect(reminder).ToHaveValueAsync(initialReminder);
        await Expect(reminder).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await reminder.FillAsync(newReminder);
        await reminder.PressAsync("Tab");

        await date.PressAsync("ArrowDown");
        var calendar = form.GetByRole(AriaRole.Dialog);
        var day = calendar.GetByRole(AriaRole.Gridcell).And(calendar.Locator("[tabindex='0']"));
        await Expect(day).ToBeFocusedAsync();
        await day.PressAsync("ArrowRight");
        await Expect(day).ToHaveAttributeAsync("data-date", "2024-02-11");
        await day.PressAsync("Enter");
        await Expect(calendar).ToBeHiddenAsync();
        await Expect(date).ToBeFocusedAsync();
        await Expect(date).ToHaveValueAsync(chinese ? "2024/2/11" : "2/11/2024");
        await Expect(time).ToHaveValueAsync(initialTime);
        await time.FillAsync(newTime);
        await time.PressAsync("Tab");
        await submit.ClickAsync();
        await Expect(form.GetByTestId("chronos-schedule-status"))
            .ToHaveTextAsync("10:25 · 2024-02-11 16:20 · 2024-02-12 – 2024-02-20");
        AssertNoUnexpectedBrowserErrors("localized scheduling form");
    }

    [Fact]
    public async Task RangeDisplaysDraftErrorsAndAcceptsCrossMonthSelectionWithKeyboardAndPointer()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        await Expect(Page.GetByText("Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var form = Page.GetByRole(AriaRole.Region, new() { Name = "Scheduling fields" });
        await form.GetByText("Edit a schedule", new() { Exact = true }).ClickAsync();
        var start = form.GetByRole(AriaRole.Combobox, new() { Name = "Start date", Exact = true });
        var end = form.GetByRole(AriaRole.Combobox, new() { Name = "End date", Exact = true });
        var submit = form.GetByRole(AriaRole.Button, new() { Name = "Save availability" });
        await Expect(start).ToHaveValueAsync("2/12/2024");
        await start.PressAsync("ArrowDown");
        var calendar = form.GetByRole(AriaRole.Dialog, new() { Name = "Choose a date" });
        var focusedDay = calendar.GetByRole(AriaRole.Gridcell).And(calendar.Locator("[tabindex='0']"));
        await Expect(focusedDay).ToBeFocusedAsync();
        await focusedDay.PressAsync("PageDown");
        await Expect(focusedDay).ToHaveAttributeAsync("data-date", "2024-03-12");
        await focusedDay.PressAsync("Enter");
        await Expect(start).ToHaveValueAsync("3/12/2024");
        await Expect(start).ToHaveAccessibleDescriptionAsync("The start date must be on or before the end date.");
        await submit.ClickAsync();
        await Expect(form.GetByTestId("chronos-schedule-status")).ToHaveTextAsync("Correct the scheduling fields.");

        await end.FillAsync("");
        await end.PressAsync("Tab");
        await Expect(end).ToHaveAccessibleDescriptionAsync("Enter both a start date and an end date.");
        await end.FillAsync("4/20/2024");
        await end.PressAsync("Tab");
        await end.PressAsync("ArrowDown");
        await Expect(focusedDay).ToBeFocusedAsync();
        await calendar.GetByRole(AriaRole.Gridcell, new() { Name = "Sunday, April 21, 2024", Exact = true }).ClickAsync();
        await Expect(form.GetByText("Selected range: 3/12/2024 to 4/21/2024", new() { Exact = true })).ToBeVisibleAsync();
        await end.PressAsync("ArrowDown");
        await Expect(focusedDay).ToBeFocusedAsync();
        await focusedDay.PressAsync("PageDown");
        await focusedDay.PressAsync("Escape");
        await Expect(end).ToBeFocusedAsync();
        await Expect(end).ToHaveValueAsync("4/21/2024");
        await submit.ClickAsync();
        await Expect(form.GetByTestId("chronos-schedule-status"))
            .ToHaveTextAsync("09:15 · 2024-02-10 14:35 · 2024-03-12 – 2024-04-21");
        AssertNoUnexpectedBrowserErrors("cross-month range form");
    }
}
