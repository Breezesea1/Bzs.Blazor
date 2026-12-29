using Bzs.Blazor.Demo.Client;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

[Collection(DemoCollection.Name)]
public sealed class RecordDisplayBrowserTests(DemoServerFixture server) : BrowserGatePageTest
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RecordKeepsItsIdentityAndUpdatesMeasuresAndEventsInEachLanguage(bool chinese)
    {
        BeginBrowserGateTest(chinese ? "zh-Hans" : "en-US");
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation,
            chinese ? DemoDestinationUrls.Chinese : DemoDestinationUrls.English));
        var record = Page.GetByRole(AriaRole.Region, new() { Name = chinese ? "货运记录" : "Shipment record" });
        await Expect(record.GetByText("RX-204", new() { Exact = true })).ToBeVisibleAsync(new() { Timeout = 5000 });
        await Expect(record.GetByText(chinese ? "1,234.50 千克" : "1,234.50 kg", new() { Exact = true })).ToBeVisibleAsync();
        var events = record.GetByRole(AriaRole.List).GetByRole(AriaRole.Listitem);
        await Expect(events.Nth(0)).ToContainTextAsync(chinese ? "货运记录已建立" : "Shipment created");
        await Expect(events.Nth(0)).ToContainTextAsync(chinese ? "2026/3/7" : "3/7/2026 9:00 AM");
        await Expect(events.Nth(1)).ToContainTextAsync(chinese ? "已装箱" : "Packed");

        var update = chinese ? "应用称重更新" : "Apply weighing update";
        await record.GetByRole(AriaRole.Button, new() { Name = update }).ClickAsync();
        await Expect(record.GetByText(chinese ? "1,250.75 千克" : "1,250.75 kg", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(events.Nth(2)).ToContainTextAsync(chinese ? "重量已确认" : "Weight confirmed");
        await Expect(record.GetByText("RX-204", new() { Exact = true })).ToBeVisibleAsync();
        await record.GetByText(chinese ? "查看 Razor 示例" : "View Razor example", new() { Exact = true }).ClickAsync();
        await Expect(record.GetByLabel("Razor", new() { Exact = true })).ToContainTextAsync(update);
        AssertNoUnexpectedBrowserErrors("localized record update");
    }

    [Fact]
    public async Task LongAndMissingValuesReflowWithEnlargedTextAndForcedColours()
    {
        BeginBrowserGateTest();
        await Page.SetViewportSizeAsync(360, 900);
        await Page.EmulateMediaAsync(new() { ForcedColors = ForcedColors.Active });
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.English));
        var record = Page.GetByRole(AriaRole.Region, new() { Name = "Shipment record" });
        await record.EvaluateAsync("element => element.style.fontSize = '200%'");

        await Expect(record.GetByText("HUB-938601775122334455667788990011223344556677889900", new() { Exact = true })).ToBeVisibleAsync();
        Assert.True(await record.EvaluateAsync<bool>("element => element.scrollWidth <= element.clientWidth + 1"));

        await record.GetByRole(AriaRole.Button, new() { Name = "Show pending shipment" }).ClickAsync();
        await Expect(record.GetByText("RX-205", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(record.GetByText("Not available", new() { Exact = true })).ToHaveCountAsync(3);
        await Expect(record.GetByText("No events yet", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(record.GetByRole(AriaRole.Listitem)).ToHaveCountAsync(0);
        Assert.True(await record.EvaluateAsync<bool>("element => element.scrollWidth <= element.clientWidth + 1"));
        AssertNoUnexpectedBrowserErrors("record display reflow");
    }
}

[Collection(StandaloneWebAssemblyCollection.Name)]
public sealed class RecordDisplayStandaloneBrowserTests(StandaloneWebAssemblyFixture server) : BrowserGatePageTest
{
    [Fact]
    public async Task LanguageSwitchKeepsTheShipmentIdentityAndLoadsTheLocalizedEmptyHistory()
    {
        BeginBrowserGateTest();
        await Page.GotoAsync(server.Urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.English));
        var shipment = Page.GetByRole(AriaRole.Region, new() { Name = "Shipment record" });
        await Expect(shipment.GetByText("RX-204", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(shipment.GetByText("1,234.50 kg", new() { Exact = true })).ToBeVisibleAsync();
        await Page.GetByRole(AriaRole.Radiogroup, new() { Name = "Catalog language" })
            .GetByText("中文", new() { Exact = true }).ClickAsync();
        await Expect(Page).ToHaveURLAsync(server.Urls.To(DemoCatalogDestinations.Foundation, DemoDestinationUrls.Chinese));
        shipment = Page.GetByRole(AriaRole.Region, new() { Name = "货运记录" });
        await Expect(shipment.GetByText("RX-204", new() { Exact = true })).ToBeVisibleAsync();
        await Expect(shipment.GetByText("1,234.50 千克", new() { Exact = true })).ToBeVisibleAsync();
        await shipment.GetByRole(AriaRole.Button, new() { Name = "查看待处理货物" }).ClickAsync();
        await Expect(shipment.GetByText("暂无数据", new() { Exact = true })).ToHaveCountAsync(3);
        await Expect(shipment.GetByText("暂无事件", new() { Exact = true })).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("record display in standalone WebAssembly");
    }
}
