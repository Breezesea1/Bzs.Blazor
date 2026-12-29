using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public sealed partial class ReferenceSpecialTests
{
    [Fact]
    public async Task ListActivatesReportsAndCanShowOnlyFavorites()
    {
        var (preview, setting) = await OpenExampleAsync("list", "List", "Show favorites only");
        var sales = Named(preview, AriaRole.Button, "Sales report");
        var stock = Named(preview, AriaRole.Button, "Stock report");

        await stock.PressAsync("Enter");
        await Expect(Text(preview, "Opened · Stock report")).ToBeVisibleAsync();
        await Expect(stock).ToHaveAttributeAsync("aria-pressed", "true");

        await setting.ClickAsync();
        await Expect(stock).ToHaveCountAsync(0);
        await sales.PressAsync("Space");
        await Expect(Text(preview, "Opened · Sales report")).ToBeVisibleAsync();
        await Expect(sales).ToHaveAttributeAsync("aria-pressed", "true");
    }

    [Fact]
    public async Task VirtualListUsesViewportHeightForKeyboardPageNavigation()
    {
        var (preview, setting) = await OpenExampleAsync("virtual-list", "Virtual list", "Show a taller list");
        var first = Named(preview, AriaRole.Button, "Parcel 1");
        var fifth = Named(preview, AriaRole.Button, "Parcel 5");
        var eighth = Named(preview, AriaRole.Button, "Parcel 8");
        await Expect(Named(preview, AriaRole.Button, "Parcel 200")).ToHaveCountAsync(0);

        await first.PressAsync("PageDown");
        await Expect(fifth).ToBeFocusedAsync();
        await fifth.PressAsync("Enter");
        await Expect(Text(preview, "Picked · Parcel 5")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await fifth.PressAsync("Home");
        await Expect(first).ToBeFocusedAsync();
        await first.PressAsync("PageDown");
        await Expect(eighth).ToBeFocusedAsync();
        await eighth.PressAsync("Space");
        await Expect(Text(preview, "Picked · Parcel 8")).ToBeVisibleAsync();
        AssertNoUnexpectedBrowserErrors("virtual list reference");
    }

    [Fact]
    public async Task TransferMovesSelectedPermissionAndLocksAssignmentInChinese()
    {
        var (preview, setting) = await OpenExampleAsync("transfer", "穿梭框", "锁定分配", chinese: true);
        var available = Named(preview, AriaRole.Group, "可用权限");
        var assigned = Named(preview, AriaRole.Group, "已分配权限");
        var move = Named(preview, AriaRole.Button, "移至已选");

        await Named(available, AriaRole.Button, "查看报表").PressAsync("Space");
        await move.PressAsync("Enter");
        await Expect(Text(preview, "已分配 · 1")).ToBeVisibleAsync();
        await Expect(Named(assigned, AriaRole.Button, "查看报表")).ToBeVisibleAsync();

        await setting.ClickAsync();
        await Expect(Named(assigned, AriaRole.Button, "查看报表")).ToHaveCountAsync(0);
        await Expect(Text(assigned, "查看报表")).ToBeVisibleAsync();
        await Expect(Named(preview, AriaRole.Button, "移至可用")).ToBeDisabledAsync();
        await Expect(Text(preview, "已分配 · 1")).ToBeVisibleAsync();
    }
}
