using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace Bzs.Blazor.BrowserTests;

public abstract partial class CatalogInventoryJourney
{
    // Compare only things the browser presents. Generated IDs, private classes, Blazor
    // markers and the Razor snippet are excluded. Behavior-only settings use the probes below.
    private static Task<string> ReadPreviewAsync(ILocator preview) => preview.EvaluateAsync<string>(
        """
        root => {
            const origin = root.getBoundingClientRect();
            const state = [root.innerText];
            for (const element of root.querySelectorAll('*')) {
                if (!element.getClientRects().length) continue;
                const style = getComputedStyle(element);
                if (style.visibility !== 'visible') continue;
                const rect = element.getBoundingClientRect();
                const attributes = [...element.attributes]
                    .filter(attr => /^(aria-(checked|disabled|expanded|invalid|label|pressed|readonly|required|selected|valuemax|valuemin|valuenow)|href|accept|step|type|multiple|readonly|required|disabled|role)$/.test(attr.name))
                    .map(attr => [attr.name, attr.value]).sort();
                state.push([
                    element.localName, attributes, element.value, element.checked,
                    ...[rect.x - origin.x, rect.y - origin.y, rect.width, rect.height].map(Math.round),
                    style.color, style.backgroundColor, style.backgroundImage, style.fontSize,
                    style.fontWeight, style.boxShadow, style.borderRadius, style.gap
                ]);
            }
            return JSON.stringify(state);
        }
        """);

    private async Task<bool> AssertPreviewBehaviorAsync(string slug, ILocator preview)
    {
        ILocator Control(AriaRole role, string chinese, string english) => Named(preview, role, Localized(chinese, english));
        ILocator Text(string chinese, string english) => preview.GetByText(Localized(chinese, english), new() { Exact = true });
        ILocator Overlay(AriaRole role, string chinese, string english) => Named(Main, role, Localized(chinese, english));

        switch (slug)
        {
            case "accordion":
                await Control(AriaRole.Button, "退货", "Returns").PressAsync("Enter");
                await Expect(Control(AriaRole.Region, "配送", "Shipping")).ToBeVisibleAsync();
                await Expect(Control(AriaRole.Region, "退货", "Returns")).ToBeVisibleAsync();
                break;

            case "autocomplete":
                var city = Control(AriaRole.Combobox, "城市", "City");
                await city.FillAsync(Localized("松", "p"));
                await Expect(city).ToHaveAttributeAsync("aria-expanded", "false");
                await city.FillAsync(Localized("松岭", "pi"));
                await Control(AriaRole.Option, "松岭", "Pinecrest").ClickAsync();
                await Expect(Text("城市 · 松岭", "City · Pinecrest")).ToBeVisibleAsync();
                break;

            case "cascader":
                await Control(AriaRole.Combobox, "区域", "Region").SelectOptionAsync(new SelectOptionValue
                {
                    Label = Localized("山区", "Mountains"),
                });
                await Control(AriaRole.Combobox, "配送站", "Depot").SelectOptionAsync(new SelectOptionValue
                {
                    Label = Localized("山顶站", "Summit depot"),
                });
                await Expect(Text("路线 · 山区 / 山顶站", "Route · Mountains / Summit depot")).ToBeVisibleAsync();
                break;

            case "color-picker":
                await Control(AriaRole.Button, "强调色", "Accent colour").PressAsync("Enter");
                await Overlay(AriaRole.Button, "琥珀", "Amber").ClickAsync();
                await Overlay(AriaRole.Button, "应用颜色", "Apply colour").ClickAsync();
                await Expect(Text("强调色 · #B65B1A", "Accent colour · #B65B1A")).ToBeVisibleAsync();
                break;

            case "command-palette":
                var openCommands = Control(AriaRole.Button, "打开命令", "Open commands");
                var paletteId = await openCommands.GetAttributeAsync("aria-controls");
                Assert.False(string.IsNullOrWhiteSpace(paletteId));
                var target = Page.Locator($"[id='{paletteId}']");
                var commands = Overlay(AriaRole.Dialog, "文档命令", "Document commands");
                await Expect(target).ToHaveCountAsync(1);
                await Expect(commands).ToHaveCountAsync(0);
                await openCommands.PressAsync("Enter");
                var export = commands.GetByText(Localized("导出报表", "Export report"), new() { Exact = true });
                await Expect(export).ToBeVisibleAsync();
                await Expect(target).ToHaveCountAsync(1);
                await Expect(commands).ToHaveAttributeAsync("id", paletteId!);
                await Expect(openCommands).ToHaveAttributeAsync("aria-controls", paletteId!);
                await Expect(commands.GetByRole(AriaRole.Option, new() { NameRegex =
                    new Regex(Localized("导出报表", "Export report")) })).ToBeDisabledAsync();
                await Page.Keyboard.PressAsync("Escape");
                await Expect(commands).ToBeHiddenAsync();
                await Expect(openCommands).ToHaveAttributeAsync("aria-controls", paletteId!);
                await Expect(target).ToHaveCountAsync(1);
                await Expect(openCommands).ToBeFocusedAsync();
                break;

            case "confirmation":
                await Control(AriaRole.Button, "检查归档操作", "Review archive action").PressAsync("Enter");
                var confirm = Overlay(AriaRole.Dialog, "归档草稿？", "Archive draft?");
                await Named(confirm, AriaRole.Button, Localized("归档", "Archive")).PressAsync("Enter");
                await Expect(Text("已确认", "Confirmed")).ToBeVisibleAsync();
                break;

            case "context-menu":
                await preview.GetByText(Localized("季度报表 · 右键或 Shift+F10", "Quarterly report · right-click or Shift+F10"),
                    new() { Exact = true }).ClickAsync(new() { Button = MouseButton.Right });
                await Overlay(AriaRole.Menuitem, "新建副本", "Duplicate").PressAsync("Enter");
                await Expect(Text("· 副本 1", "· Copies 1")).ToBeVisibleAsync();
                break;

            case "date-input":
                await Control(AriaRole.Combobox, "发货日期", "Dispatch date").PressAsync("ArrowDown");
                var calendar = Overlay(AriaRole.Dialog, "选择日期", "Choose a date");
                await Named(calendar, AriaRole.Button, Localized("清除", "Clear")).ClickAsync();
                await Expect(Text("发货日期 · 未选择日期", "Dispatch date · No date selected")).ToBeVisibleAsync();
                break;

            case "date-range-input":
                var dates = preview.GetByRole(AriaRole.Combobox);
                await Expect(dates).ToHaveCountAsync(2);
                await dates.First.FillAsync(Localized("2026/6/9", "6/9/2026"));
                await dates.First.PressAsync("Tab");
                await Expect(dates.First).ToHaveAttributeAsync("aria-invalid", "true");
                await Expect(Text("预订时段 · 2026-06-12 – 2026-06-18", "Booking window · 2026-06-12 – 2026-06-18"))
                    .ToBeVisibleAsync();
                break;

            case "dialog":
                await Control(AriaRole.Button, "修改草稿", "Edit draft").PressAsync("Enter");
                var dialog = Overlay(AriaRole.Dialog, "草稿内容", "Draft content");
                await Expect(dialog).ToBeVisibleAsync();
                await Page.Mouse.ClickAsync(2, 2);
                await Expect(dialog).ToBeVisibleAsync();
                await Named(dialog, AriaRole.Button, Localized("返回", "Return")).PressAsync("Enter");
                await Expect(dialog).ToBeHiddenAsync();
                break;

            case "drawer":
                await Control(AriaRole.Button, "查看版本详情", "View revision").PressAsync("Enter");
                var drawer = Overlay(AriaRole.Dialog, "版本详情", "Revision details");
                await Expect(drawer).ToBeVisibleAsync();
                var geometry = await drawer.BoundingBoxAsync();
                Assert.NotNull(geometry);
                Assert.True(geometry.Width >= Page.ViewportSize!.Width * 0.9,
                    $"The bottom drawer covered only {geometry.Width}px of the viewport.");
                await Named(drawer, AriaRole.Button, Localized("收起", "Dismiss")).PressAsync("Enter");
                break;

            case "effect-status":
                await Control(AriaRole.Button, "开始上传", "Start upload").PressAsync("Enter");
                await Control(AriaRole.Button, "完成上传", "Finish upload").PressAsync("Enter");
                await Expect(Text("上传失败，请重试。", "Upload failed. Try again.")).ToBeVisibleAsync();
                break;

            case "effect-text":
                var headingText = Localized("冬日海岸", "Winter coast");
                await Control(AriaRole.Textbox, "标题文字", "Heading text").FillAsync(headingText);
                await Expect(preview.GetByRole(AriaRole.Heading)).ToHaveAccessibleNameAsync(headingText);
                break;

            case "fluid-menu":
                await Control(AriaRole.Button, "工作区视图 · 概览", "Workspace views · Overview").PressAsync("Enter");
                await Overlay(AriaRole.Menuitemcheckbox, "活动", "Activity").PressAsync("Enter");
                await Expect(Text("当前视图 · 活动", "Current view · Activity")).ToBeVisibleAsync();
                break;

            case "menu":
                var menuTrigger = Control(AriaRole.Button, "文件", "File");
                await menuTrigger.ScrollIntoViewIfNeededAsync();
                await menuTrigger.PressAsync("Enter");
                var menu = Overlay(AriaRole.Menu, "文件操作", "File commands");
                await Expect(menu).ToBeVisibleAsync();
                Assert.True((await menu.BoundingBoxAsync())!.Y < (await menuTrigger.BoundingBoxAsync())!.Y,
                    "Top-start menu should open above its trigger.");
                await Page.Keyboard.PressAsync("Escape");
                break;

            case "menu-item":
                await Control(AriaRole.Button, "显示", "View").PressAsync("Enter");
                await Expect(Overlay(AriaRole.Menuitemcheckbox, "网格线", "Grid lines")).ToBeDisabledAsync();
                await Page.Keyboard.PressAsync("Escape");
                break;

            case "multi-select":
            case "select":
                await (slug == "select" ? Control(AriaRole.Combobox, "办公室", "Office")
                    : Control(AriaRole.Combobox, "主题", "Topics")).PressAsync("Enter");
                await Expect(slug == "select" ? Overlay(AriaRole.Searchbox, "查找办公室", "Find an office")
                    : Overlay(AriaRole.Searchbox, "查找主题", "Find a topic")).ToBeVisibleAsync();
                await Page.Keyboard.PressAsync("Escape");
                break;

            case "navigation-drawer":
                var openNavigation = Control(AriaRole.Button, "打开项目导航", "Open project navigation");
                await openNavigation.PressAsync("Enter");
                var navigation = Overlay(AriaRole.Navigation, "项目导航", "Project navigation");
                await Expect(navigation).ToBeVisibleAsync();
                var close = Named(navigation, AriaRole.Button, Localized("关闭项目导航", "Close project navigation"));
                var backdrop = navigation.Locator("[data-bzs-backdrop='navigation-drawer']");
                await Expect(backdrop).ToBeVisibleAsync();
                var backdropBox = await backdrop.BoundingBoxAsync();
                Assert.NotNull(backdropBox);
                await backdrop.ClickAsync(new()
                {
                    Position = new() { X = backdropBox.Width - 8, Y = backdropBox.Height / 2 },
                });
                await Expect(close).ToBeVisibleAsync();
                await Expect(Navigation).ToBeVisibleAsync(new() { Timeout = CheckTimeout });
                await close.ClickAsync();
                await Expect(navigation).ToBeHiddenAsync();
                await Expect(Navigation).ToBeVisibleAsync(new() { Timeout = CheckTimeout });
                await openNavigation.ClickAsync();
                await Named(navigation, AriaRole.Button, Localized("归档项目", "Archived projects")).ClickAsync();
                await Expect(navigation).ToBeHiddenAsync();
                await Expect(Control(AriaRole.Heading, "归档项目", "Archived projects")).ToBeVisibleAsync();
                await Expect(Navigation).ToBeVisibleAsync(new() { Timeout = CheckTimeout });
                break;

            case "notification-center":
                await Control(AriaRole.Button, "添加通知", "Add notice").PressAsync("Enter");
                await Expect(Text("同步完成 1", "Sync complete 1")).ToBeVisibleAsync();
                var historyTrigger = preview.GetByRole(AriaRole.Button, new()
                {
                    NameRegex = new Regex(Localized("^同步记录", "^Sync history")),
                });
                await historyTrigger.PressAsync("Enter");
                var history = Overlay(AriaRole.Dialog, "同步记录", "Sync history");
                await Expect(history).ToBeVisibleAsync();
                await Expect(history.GetByText(Localized("同步完成 1", "Sync complete 1"), new() { Exact = true }))
                    .ToHaveCountAsync(0);
                await Page.Keyboard.PressAsync("Escape");
                await Expect(history).ToHaveCountAsync(0);
                await Expect(historyTrigger).ToBeFocusedAsync();
                break;

            case "optical-background":
                await ExpectOpticalBackgroundAsync(preview, opaque: false);
                var opticalText = Control(AriaRole.Textbox, "预览文字", "Preview text");
                await Expect(opticalText).ToHaveValueAsync("Orion");
                await opticalText.FillAsync("Orion 2");
                await opticalText.PressAsync("Tab");
                await Expect(opticalText).ToHaveValueAsync("Orion 2");
                break;

            case "overlay-host":
                await Control(AriaRole.Button, "发送本地通知", "Show local message").PressAsync("Enter");
                await Expect(Main.GetByText(Localized("请检查草稿。", "Review the draft."), new() { Exact = true }))
                    .ToBeVisibleAsync();
                break;

            case "page-transition":
                await Control(AriaRole.Button, "打开详情", "Open details").PressAsync("Enter");
                var heading = Control(AriaRole.Heading, "项目详情", "Project details");
                await Expect(heading).ToBeVisibleAsync();
                await Expect(heading).ToBeFocusedAsync();
                break;

            case "popover":
                var popoverTrigger = Control(AriaRole.Button, "检查版本", "Check version");
                await popoverTrigger.PressAsync("Enter");
                var popover = Overlay(AriaRole.Region, "版本详情", "Version details");
                await Expect(popover).ToBeVisibleAsync();
                var panelBox = (await popover.BoundingBoxAsync())!;
                var anchorBox = (await popoverTrigger.BoundingBoxAsync())!;
                Assert.InRange(Math.Abs(panelBox.X + panelBox.Width - anchorBox.X - anchorBox.Width), 0, 4);
                await Page.Keyboard.PressAsync("Escape");
                break;

            case "slider":
                var slider = Control(AriaRole.Slider, "音量", "Volume");
                await slider.PressAsync("Home");
                await slider.PressAsync("ArrowRight");
                await Expect(slider).ToHaveValueAsync("10");
                await Expect(Text("音量 · 10%", "Volume · 10%")).ToBeVisibleAsync();
                break;

            case "range-slider":
                await preview.GetByRole(AriaRole.Slider).First.PressAsync("ArrowRight");
                await Expect(Text("温度范围 · 30–80 °C", "Temperature band · 30–80 °C")).ToBeVisibleAsync();
                break;

            case "splitter":
                var splitter = Control(AriaRole.Separator, "导航窗格大小", "Navigation pane size");
                await splitter.PressAsync("ArrowRight");
                await Expect(splitter).ToHaveAttributeAsync("aria-valuenow", "60");
                break;

            case "tabs":
                var today = Control(AriaRole.Tab, "今天", "Today");
                var later = Control(AriaRole.Tab, "之后", "Later");
                await today.PressAsync("ArrowRight");
                await Expect(later).ToBeFocusedAsync();
                await Expect(today).ToHaveAttributeAsync("aria-selected", "true");
                await later.PressAsync("Enter");
                await Expect(Text("准备发布", "Prepare release")).ToBeVisibleAsync();
                break;

            case "tag-input":
                await Control(AriaRole.Combobox, "主题", "Topics").FillAsync(Localized("设", "Des"));
                await Control(AriaRole.Option, "设计", "Design").ClickAsync();
                await Expect(Text("标签 · 设计", "Tags · Design")).ToBeVisibleAsync();
                break;

            case "text-input":
                var input = Control(AriaRole.Textbox, "项目名称", "Project name");
                await input.FillAsync("Orion");
                await Expect(input).ToBeFocusedAsync();
                await Expect(Text("项目名称 · Orion", "Project name · Orion")).ToBeVisibleAsync();
                break;

            case "tooltip":
                var trigger = Control(AriaRole.Button, "刷新", "Refresh");
                await trigger.HoverAsync();
                await Expect(Overlay(AriaRole.Tooltip, "重新读取当前列表。", "Reload the current list.")).ToBeVisibleAsync();
                await Page.Mouse.MoveAsync(1, 1);
                break;

            case "tree-select":
                await Control(AriaRole.Button, "项目文件夹", "Project folder").PressAsync("Enter");
                var project = Overlay(AriaRole.Treeitem, "项目", "Project");
                var archive = Overlay(AriaRole.Treeitem, "归档", "Archive");
                await Expect(project).ToBeFocusedAsync();
                await project.PressAsync("ArrowDown");
                await Expect(archive).ToBeFocusedAsync();
                await archive.PressAsync("Enter");
                await Expect(Text("文件夹 · 归档", "Folder · Archive")).ToBeVisibleAsync();
                break;

            case "tree-view":
                await Control(AriaRole.Treeitem, "项目", "Projects").PressAsync("ArrowRight");
                await Expect(Control(AriaRole.Treeitem, "归档", "Archive")).ToBeDisabledAsync();
                break;

            default:
                return false;
        }

        return true;
    }

    private async Task ExpectOpticalBackgroundAsync(ILocator preview, bool opaque)
    {
        await using var canvas = await preview.Locator("canvas").First.ElementHandleAsync();
        await Page.WaitForFunctionAsync(
            """
            ({ canvas, opaque }) => {
                const context = canvas.getContext('2d');
                const alpha = context?.getImageData(0, 0, 1, 1).data[3];
                return alpha === (opaque ? 255 : 0);
            }
            """,
            new { canvas, opaque }, new() { Timeout = CheckTimeout });
    }
}
