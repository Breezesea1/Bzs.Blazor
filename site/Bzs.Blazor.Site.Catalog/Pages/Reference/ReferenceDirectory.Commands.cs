using Bzs.Blazor.Site.Client.Examples;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Site.Client;

internal static partial class ReferenceDirectory
{
    private static ReferenceEntry[] Commands() =>
    [
        Entry<ButtonGroupExample>(typeof(BzsButtonGroup), "button-group", "ButtonGroup", DemoCatalogDestinations.Foundation, "split-button",
            new("按钮组", "Button group"),
            new("停用第二个命令", "Disable the second command"),
            new("把处理同一份文档的命令放在一起，清楚标出每个动作。", "Keep commands for a single document together and label each action."),
            new("AccessibleName 描述整组用途。把按钮放在 ChildContent 中，各自处理 Click。", "AccessibleName describes the group. Place buttons in ChildContent and handle each Click separately."),
            new("按 Tab 逐个访问可用按钮，空格或回车执行当前命令。", "Tab through enabled buttons. Use Space or Enter to activate one.")),
        Entry<IconButtonExample>(typeof(BzsIconButton), "icon-button", "IconButton", DemoCatalogDestinations.Foundation, "button",
            new("图标按钮", "Icon button"),
            new("放大按钮", "Use a large button"),
            new("在紧凑工具栏中用熟悉的符号表示命令。", "Use a familiar symbol for a toolbar command in limited space."),
            new("Icon 提供图形。AccessibleName 是必填的动作名称，Size 控制目标大小。", "Icon supplies the geometry. AccessibleName is the required action label. Size changes the target."),
            new("使用 Tab 定位，再按空格或回车。辅助技术可读出动作名称。", "Tab to the control and press Space or Enter. Assistive technology reads the action name.")),
        Entry<LinkExample>(typeof(BzsLink), "link", "Link", DemoCatalogDestinations.Foundation, "button",
            new("链接", "Link"),
            new("跳到第二节", "Link to section two"),
            new("使用有意义的链接文字指向页面或锚点。", "Use descriptive link text for a page or an anchor."),
            new("Href 指定目标。ChildContent 提供链接名称，也可在文字旁放置装饰图标。", "Href selects the target. ChildContent supplies the link name and can pair text with a decorative icon."),
            new("按 Tab 选择链接，回车跳转。为页面内目标提供可聚焦的标题。", "Tab to the link and press Enter. Give an in-page destination a focusable heading.")),
        Entry<TypographyExample>(typeof(BzsTypography), "typography", "Typography", DemoCatalogDestinations.Foundation, "link",
            new("排版", "Typography"),
            new("使用辅助文字", "Use supporting text"),
            new("区分内容标题与辅助说明，保持文档标题层级。", "Distinguish a heading from a note while keeping heading levels in order."),
            new("HeadingLevel 选择语义标题。辅助段落使用 Supporting，文字放在 ChildContent。", "HeadingLevel selects the semantic heading. Supporting styles a note. Supply the text in ChildContent."),
            new("普通文字不进入 Tab 顺序。读屏用户可用标题导航到第三层级。", "Static text adds no Tab stop. Screen reader users can navigate to the level-three heading.")),
        Entry<SplitButtonExample>(typeof(BzsSplitButton), "split-button", "SplitButton", DemoCatalogDestinations.Overlays, "menu",
            new("拆分按钮", "Split button"),
            new("停用主操作", "Disable the primary action"),
            new("突出常用操作，把备用命令放进相邻的菜单。", "Keep the frequent action visible and put alternatives in the adjacent menu."),
            new("PrimaryContent 和 PrimaryClick 负责主操作。MenuAccessibleName 标识菜单触发器，ChildContent 包含 BzsMenuItem。", "PrimaryContent and PrimaryClick define the main action. MenuAccessibleName labels the trigger. Place BzsMenuItem choices in ChildContent."),
            new("两个按钮可独立聚焦和禁用。用方向键选择菜单项，按 Esc 返回菜单触发器。", "Each button can be focused or disabled independently. Arrow through choices and press Escape to return to the trigger.")),
    ];
}
