using System.Text.RegularExpressions;
using Bzs.Blazor.Site.Client;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class AppointmentBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task KeyboardEntryRecoversFromBothErrorsAndAcceptsTheIntendedAppointment(bool chinese)
    {
        BeginBrowserGateTest(chinese ? "zh-Hans" : "en-US");
        var url = server.Urls.To(DemoCatalogDestinations.Appointment,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English);
        await Page.GotoAsync(url);
        await AppointmentJourney.ExerciseFormAsync(Page, chinese, touch: false);
        await AppointmentJourney.VerifyRazorAsync(Page, chinese, touch: false);
        await Expect(Page).ToHaveURLAsync(url);
        AssertNoUnexpectedBrowserErrors("appointment keyboard entry");
    }
}

internal static class AppointmentJourney
{
    internal static async Task ExerciseFormAsync(IPage page, bool chinese, bool touch)
    {
        var form = page.GetByRole(AriaRole.Form, new() { Name = chinese ? "填写预约" : "Schedule an appointment" });
        var dateTime = form.GetByRole(AriaRole.Group, new() { Name = chinese ? "预约日期和时间" : "Appointment date and time" });
        var date = dateTime.GetByRole(AriaRole.Combobox, new() { Name = chinese ? "日期" : "Date", Exact = true });
        var time = dateTime.GetByRole(AriaRole.Textbox, new() { Name = chinese ? "时间" : "Time", Exact = true });
        var range = form.GetByRole(AriaRole.Group, new() { Name = chinese ? "后续联系日期范围" : "Follow-up date range" });
        var start = range.GetByRole(AriaRole.Combobox, new() { Name = chinese ? "开始日期" : "Start date" });
        var end = range.GetByRole(AriaRole.Combobox, new() { Name = chinese ? "结束日期" : "End date" });
        var colour = form.GetByRole(AriaRole.Button, new() { Name = chinese ? "日历颜色" : "Calendar colour" });
        var rating = form.GetByRole(AriaRole.Radiogroup, new() { Name = chinese ? "优先级" : "Priority" });
        var code = form.GetByRole(AriaRole.Textbox, new() { Name = chinese ? "示例预约编号" : "Demo booking code" });
        var submit = form.GetByRole(AriaRole.Button, new() { Name = chinese ? "确认预约" : "Confirm appointment" });
        var status = form.GetByRole(AriaRole.Status, new() { Name = chinese ? "提交状态" : "Submission status" });
        var result = page.GetByRole(AriaRole.Region, new() { Name = chinese ? "已接受的预约" : "Accepted appointment" });

        await Expect(submit).ToBeEnabledAsync(new() { Timeout = 10000 });
        await Expect(date).ToHaveValueAsync(chinese ? "2027/2/10" : "2/10/2027");
        // Short-time patterns and the en-US day-period separator vary across runtimes.
        await Expect(time).ToHaveValueAsync(chinese ? new Regex("^(14:35|下午\\s*2:35)$") : new Regex("^2:35[ \u202F]PM$"));
        await EnterAsync(time, chinese ? "16:20" : "4:20 PM", touch);

        await ActivateAsync(colour, touch);
        var palette = page.GetByRole(AriaRole.Dialog, new() { Name = chinese ? "选择颜色" : "Choose a colour" });
        await ActivateAsync(palette.GetByRole(AriaRole.Button, new() { Name = chinese ? "深青色" : "Teal" }), touch);
        await ActivateAsync(palette.GetByRole(AriaRole.Button, new() { Name = chinese ? "应用颜色" : "Apply colour" }), touch);
        await Expect(colour).ToContainTextAsync("#0F766E");
        await Expect(colour).ToBeFocusedAsync();

        var fourStars = rating.GetByRole(AriaRole.Radio, new() { Name = chinese ? "4 分，满分 5 分" : "4 of 5" });
        if (touch)
        {
            await fourStars.TapAsync();
        }
        else
        {
            await rating.GetByRole(AriaRole.Radio, new() { Name = chinese ? "3 分，满分 5 分" : "3 of 5" }).PressAsync("ArrowRight");
        }
        await Expect(fourStars).ToBeCheckedAsync();

        await EnterMarchDateAsync(start, 12, chinese, touch);
        await EnterAsync(code, "ME-x", touch);
        await ActivateAsync(submit, touch);
        await Expect(status).ToHaveTextAsync(chinese ? "请更正有误的字段，然后重新提交。" : "Correct the highlighted fields and submit again.");
        await Expect(range).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(start).ToHaveAccessibleDescriptionAsync(chinese ? "开始日期不得晚于结束日期。" : "The start date must be on or before the end date.");
        await Expect(code).ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(code).ToHaveAccessibleDescriptionAsync(new Regex(chinese ? "请按要求填写所有位置。" : "Complete all positions"));
        await Expect(code).ToHaveValueAsync("ME");
        await Expect(start).ToHaveValueAsync(chinese ? "2027/3/12" : "3/12/2027");
        await Expect(end).ToHaveValueAsync(chinese ? "2027/2/20" : "2/20/2027");
        await Expect(time).ToHaveValueAsync(chinese ? new Regex("^(16:20|下午\\s*4:20)$") : new Regex("^4:20[ \u202F]PM$"));
        await Expect(colour).ToContainTextAsync("#0F766E");
        await Expect(fourStars).ToBeCheckedAsync();
        await Expect(result).ToHaveCountAsync(0);

        await EnterMarchDateAsync(end, 20, chinese, touch);
        if (touch)
        {
            await EnterAsync(code, "ME42", touch);
        }
        else
        {
            await code.PressAsync("End");
            await code.PressAsync("4");
            await Expect(code).ToHaveValueAsync("ME-4");
            await code.PressAsync("2");
        }
        await Expect(code).ToHaveValueAsync("ME-42");
        await Expect(code).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Expect(range).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await ActivateAsync(submit, touch);

        await Expect(status).ToHaveTextAsync(chinese ? "预约已接受。已接受的提交次数：1。" : "Appointment accepted. Accepted submissions: 1.");
        await Expect(result).ToContainTextAsync(chinese
            ? new Regex("2027/2/10\\s+(16:20|下午\\s*4:20)")
            : new Regex("2/10/2027\\s+4:20[ \u202F]PM"));
        await Expect(result).ToContainTextAsync(chinese ? "2027/3/12 – 2027/3/20" : "3/12/2027 – 3/20/2027");
        await Expect(result).ToContainTextAsync("#0F766E");
        await Expect(result).ToContainTextAsync(chinese ? "4 分（共 5 分）" : "4 of 5");
        await Expect(result).ToContainTextAsync("ME-42");
    }

    internal static async Task VerifyRazorAsync(IPage page, bool chinese, bool touch)
    {
        var usage = page.GetByRole(AriaRole.Region, new() { Name = chinese ? "Razor 用法" : "Razor usage" });
        var source = usage.GetByLabel("Razor", new() { Exact = true });
        await Expect(source).ToContainTextAsync(chinese ? "确认预约" : "Confirm appointment");
        foreach (var tag in new[] { "EditForm", "BzsDateTimeInput", "BzsDateRangeInput", "BzsColorPicker", "BzsRating", "BzsMaskedInput" })
        {
            await Expect(source).ToContainTextAsync($"<{tag}");
        }

        var canReadClipboard = page.Context.Browser?.BrowserType.Name == "chromium";
        if (canReadClipboard)
        {
            await page.Context.GrantPermissionsAsync(["clipboard-read", "clipboard-write"]);
        }
        var copy = usage.GetByRole(AriaRole.Button, new() { Name = chinese ? "复制 Razor" : "Copy Razor" });
        if (touch)
        {
            await copy.TapAsync();
        }
        else
        {
            await copy.ClickAsync();
        }
        await Expect(usage.GetByRole(AriaRole.Status)).ToHaveTextAsync(chinese ? "已复制 Razor。" : "Razor copied.");
        if (canReadClipboard)
        {
            Assert.Equal((await source.TextContentAsync())!.ReplaceLineEndings("\n"),
                (await page.EvaluateAsync<string>("() => navigator.clipboard.readText()")).ReplaceLineEndings("\n"));
        }
    }

    private static async Task EnterAsync(ILocator input, string value, bool touch)
    {
        if (touch) await input.TapAsync();
        await input.FillAsync(value);
        if (touch)
        {
            await input.BlurAsync();
        }
        else
        {
            await input.PressAsync("Tab");
        }
    }

    private static async Task EnterMarchDateAsync(ILocator input, int day, bool chinese, bool touch)
    {
        if (!touch)
        {
            await EnterAsync(input, chinese ? $"2027/3/{day}" : $"3/{day}/2027", touch: false);
            return;
        }

        await input.TapAsync();
        var calendar = input.Page.GetByRole(AriaRole.Dialog, new() { Name = chinese ? "选择日期" : "Choose a date" });
        await calendar.GetByRole(AriaRole.Button, new() { Name = chinese ? "下个月" : "Next month" }).TapAsync();
        await calendar.GetByRole(AriaRole.Gridcell, new() { Name = chinese ? $"3月{day}日" : $"March {day}, 2027" }).TapAsync();
        await Expect(calendar).ToHaveCountAsync(0);
    }

    private static Task ActivateAsync(ILocator button, bool touch) => touch ? button.TapAsync() : button.PressAsync("Enter");
}
