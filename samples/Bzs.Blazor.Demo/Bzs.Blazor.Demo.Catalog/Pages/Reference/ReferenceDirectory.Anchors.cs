using Bzs.Blazor.Demo.Client.Examples;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Demo.Client;

internal static partial class ReferenceDirectory
{
    private static ReferenceEntry[] Anchors() =>
    [
        Entry<MenuExample>(typeof(BzsMenu), "menu", "Menu", DemoCatalogDestinations.Overlays, "menu-item",
            new("菜单", "Menu"),
            new("在上方展开", "Open above"),
            new("把相关的即时操作收纳在一个带名称的菜单中。", "Collect related immediate actions in one named menu."),
            new("TriggerContent 提供触发器内容，ChildContent 接收菜单项，绑定 Open 同步展开状态。", "TriggerContent supplies the button label. Put items in ChildContent and bind Open to follow visibility."),
            new("按向下键打开并移动到可用项，回车执行。按 Esc 关闭并返回触发器。", "Press Down to open and navigate enabled items. Enter activates one. Escape returns to the trigger.")),
        Entry<MenuItemExample>(typeof(BzsMenuItem), "menu-item", "Menu", DemoCatalogDestinations.Overlays, "menu",
            new("菜单项", "Menu item"),
            new("停用网格线选项", "Disable the grid option"),
            new("用带选中标记的菜单项表示可切换的显示偏好。", "Represent a display preference with a checkable menu item."),
            new("Checkable 表示可以切换，使用 CheckedChanged 接受建议。Disabled 为真时跳过该命令。", "Checkable makes the item a toggle. Accept changes with CheckedChanged. Disabled makes the command unavailable."),
            new("菜单中用方向键移动，按回车执行。文字标签应在选中后保持稳定。", "Use arrows inside the menu and Enter to activate. Keep the text label stable when checked.")),
        Entry<ContextMenuExample>(typeof(BzsContextMenu), "context-menu", "Menu", DemoCatalogDestinations.Overlays, "menu",
            new("上下文菜单", "Context menu"),
            new("允许新建副本", "Allow duplication"),
            new("把快捷操作绑定到明确的目标，同时提供可发现的键盘入口。", "Attach shortcuts to a clear target and provide a discoverable keyboard entry point."),
            new("TargetContent 呈现操作目标，TargetAccessibleName 与 AccessibleName 分别标识目标和菜单。", "TargetContent renders the target. TargetAccessibleName and AccessibleName label it and its menu separately."),
            new("右键单击或聚焦目标后按 Shift+F10 打开菜单。按 Esc 返回目标。", "Right-click or focus the target and press Shift+F10. Escape returns to the target.")),
        Entry<PopoverExample>(typeof(BzsPopover), "popover", "Popover", DemoCatalogDestinations.Overlays, "tooltip",
            new("浮层", "Popover"),
            new("右对齐", "Align to the end"),
            new("在触发器附近按需显示辅助信息。", "Reveal supporting information near its trigger."),
            new("Placement 表示首选位置，组件会根据可用空间调整。ContentAccessibleName 命名内容区域。", "Placement requests a position that can adjust to fit. ContentAccessibleName identifies the content region."),
            new("回车或空格切换，Esc 关闭并返回触发器。避免在浮层中隐藏必要的表单标签。", "Enter or Space toggles the panel. Escape closes it and returns focus. Keep essential form labels visible.")),
        Entry<TooltipExample>(typeof(BzsTooltip), "tooltip", "Tooltip", DemoCatalogDestinations.Overlays, "popover",
            new("工具提示", "Tooltip"),
            new("立即显示提示", "Show immediately"),
            new("为已有明确名称的操作补充简短说明。", "Add a short explanation to an action that already has a name."),
            new("将 TriggerContent 的 Attributes 转交给可聚焦控件。Text 提供说明，ShowDelay 调整等待时间。", "Forward the TriggerContent context’s Attributes to a focusable control. Text supplies the hint and ShowDelay controls its timing."),
            new("悬停或聚焦时显示说明，按 Esc 隐藏。不要把可交互元素放在提示内。", "Hover or focus to reveal the hint. Escape hides it. Keep interactive elements outside the tooltip.")),
    ];
}
