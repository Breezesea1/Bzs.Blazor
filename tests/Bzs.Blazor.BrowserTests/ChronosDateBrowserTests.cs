using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class ChronosDateBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task StaticFormShowsALabeledNamedNativeDate()
    {
        var page = await NewObservedPageAsync(new() { JavaScriptEnabled = false });
        await page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms, DemoDestinationUrls.English));
        var input = page.GetByRole(AriaRole.Textbox, new() { Name = "Delivery date", Exact = true });
        await Expect(input).ToBeVisibleAsync();
        await Expect(input).ToHaveAttributeAsync("type", "date");
        Assert.False(string.IsNullOrWhiteSpace(await input.GetAttributeAsync("name")));
        Assert.Matches(@"^\d{4}-\d{2}-\d{2}$", await input.InputValueAsync());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ScopedDateFormSupportsPeriodSearchCancellationAndCorrection(bool chinese)
    {
        BeginBrowserGateTest(chinese ? "zh-Hans" : "en-US");
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Forms,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English));
        await Expect(Page.GetByText(chinese ? "交互运行时已就绪" : "Interactive runtime ready", new() { Exact = true })).ToBeVisibleAsync();
        var trigger = Button("Edit review date", "编辑评审日期");
        await trigger.PressAsync("Enter");
        var dialog = Page.GetByRole(AriaRole.Dialog, new() { Name = Copy("Review schedule", "评审安排"), Exact = true });
        var input = dialog.GetByRole(AriaRole.Combobox, new() { Name = Copy("Review date", "评审日期"), Exact = true });
        var panel = dialog.GetByRole(AriaRole.Dialog, new() { Name = Copy("Choose a date", "选择日期"), Exact = true });
        var focusedDay = panel.GetByRole(AriaRole.Gridcell).And(panel.Locator("[tabindex='0']"));
        var original = Copy("2/15/2025", "2025/2/15");
        await Expect(input).ToHaveValueAsync(original);
        await input.PressAsync("ArrowDown");
        await Expect(panel).ToBeVisibleAsync();
        await Expect(focusedDay).ToBeFocusedAsync();
        await Expect(panel).ToHaveCSSAsync("color-scheme", "dark");
        await Expect(panel).ToHaveCSSAsync("backdrop-filter", "none");

        var year = panel.GetByRole(AriaRole.Combobox, new() { Name = Copy("Year", "年份") });
        var month = panel.GetByRole(AriaRole.Combobox, new() { Name = Copy("Month", "月份") });
        await year.PressAsync("ArrowDown");
        await Expect(year).ToHaveAttributeAsync("aria-expanded", "true");
        await Page.Keyboard.TypeAsync("2024");
        await year.PressAsync("Enter");
        await month.PressAsync("ArrowDown");
        await Expect(month).ToHaveAttributeAsync("aria-expanded", "true");
        await Page.Keyboard.TypeAsync(Copy("Mar", "3"));
        await month.PressAsync("Escape");
        await Expect(month).ToBeFocusedAsync();
        await Expect(month).ToHaveAttributeAsync("aria-expanded", "false");
        await month.PressAsync("Escape");
        await Expect(panel).ToHaveCountAsync(0);
        await Expect(input).ToBeFocusedAsync();
        await Expect(input).ToHaveValueAsync(original);
        await input.PressAsync("Escape");
        await Expect(dialog).ToHaveCountAsync(0);
        await Expect(trigger).ToBeFocusedAsync();

        await trigger.PressAsync("Enter");
        await input.FillAsync("invalid");
        await input.PressAsync("Tab");
        await Expect(input).ToHaveAttributeAsync("aria-invalid", "true");
        Assert.Contains("chronos-review-date-error", await input.GetAttributeAsync("aria-describedby"));
        await input.PressAsync("ArrowDown");
        await Expect(focusedDay).ToBeFocusedAsync();
        await year.PressAsync("ArrowDown");
        await Expect(year).ToHaveAttributeAsync("aria-expanded", "true");
        await Page.Keyboard.TypeAsync("2024");
        await year.PressAsync("Enter");
        await Expect(panel.GetByRole(AriaRole.Gridcell, new() { Name = Copy("Friday, February 9, 2024", "2024年2月9日星期五"), Exact = true }))
            .ToBeDisabledAsync();
        await month.PressAsync("ArrowDown");
        await Expect(month).ToHaveAttributeAsync("aria-expanded", "true");
        await Page.Keyboard.TypeAsync(Copy("Mar", "3"));
        await month.PressAsync("Enter");
        await input.PressAsync("ArrowDown");
        await Expect(focusedDay).ToBeFocusedAsync();
        await focusedDay.PressAsync("Enter");
        var corrected = Copy("3/15/2024", "2024/3/15");
        await Expect(input).ToHaveValueAsync(corrected);
        await Expect(input).Not.ToHaveAttributeAsync("aria-invalid", "true");
        await Button("Save schedule", "保存安排").ClickAsync();
        await Expect(Page.GetByTestId("chronos-date-status")).ToHaveTextAsync(corrected);
        AssertNoUnexpectedBrowserErrors("scoped date form");

        string Copy(string english, string zh) => chinese ? zh : english;

        ILocator Button(string english, string zh) => Page.GetByRole(AriaRole.Button,
            new() { Name = Copy(english, zh), Exact = true });
    }
}
