using Bzs.Blazor.Demo.Client.Examples;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Demo.Client;

internal static partial class ReferenceDirectory
{
    private static ReferenceEntry[] Feedback() =>
    [
        Entry<AvatarExample>(typeof(BzsAvatar), "avatar", "Status", DemoCatalogDestinations.Feedback, "badge",
            new("头像", "Avatar"),
            new("使用大号头像", "Use a large avatar"),
            new("没有照片时，使用姓名和缩写帮助识别成员。", "Use a name and initials to identify a member without a photo."),
            new("Name 标明身份，Initials 提供缩写。Size 调整视觉尺寸，ActionContent 可放置另一个操作。", "Name identifies the person and Initials supplies the fallback. Size adjusts scale. ActionContent can host a separate action."),
            new("头像本身不需要 Tab 停靠点。为可交互的头像操作提供完整名称。", "The avatar itself needs no Tab stop. Give any interactive avatar action a full name.")),
        Entry<BadgeExample>(typeof(BzsBadge), "badge", "Status", DemoCatalogDestinations.Feedback, "message",
            new("徽章", "Badge"),
            new("超过计数上限", "Exceed the count limit"),
            new("在收件箱或状态文字旁提供紧凑的计数提示。", "Place a compact count beside an inbox or status label."),
            new("Count 提供实际数量，Maximum 限制可见位数。无计数时可使用 ChildContent。", "Count supplies the actual number. Maximum caps the display. Use ChildContent when there is no count."),
            new("用 AccessibleName 提供完整数量和含义。徽章不承担点击操作。", "Supply the exact count and meaning through AccessibleName. A badge has no activation key.")),
        Entry<ChipExample>(typeof(BzsChip), "chip", "Status", DemoCatalogDestinations.Feedback, "tag-input",
            new("标签块", "Chip"),
            new("允许移除标签", "Allow removal"),
            new("用紧凑标签表达单个筛选条件，分别控制选中和移除。", "Represent one filter and keep selection independent of removal."),
            new("Selectable 显示选择操作。使用 SelectedChanged 接受建议，RemoveRequested 由父级处理。", "Selectable exposes selection. Accept proposals through SelectedChanged and handle RemoveRequested in the parent."),
            new("按 Tab 分别进入选择与移除按钮。按空格切换，移除操作需包含标签名称。", "Tab to the separate selection and removal buttons. Toggle with Space. Name the item in its removal command.")),
        Entry<EmptyStateExample>(typeof(BzsEmptyState), "empty-state", "EmptyState", DemoCatalogDestinations.Feedback, "skeleton",
            new("空状态", "Empty state"),
            new("提供清除筛选操作", "Offer a clear action"),
            new("查询没有匹配时说明原因，给出可以恢复结果的动作。", "Explain an empty result and offer a way to recover."),
            new("Title 概括状态，Description 解释下一步。用 ActionContent 放置可选按钮。", "Title summarises the state and Description explains what to do next. Put a button in ActionContent."),
            new("只有可用操作进入 Tab 顺序。使用说明性按钮文字，并在结果恢复后提示用户。", "Only available actions enter the Tab order. Label the action and announce when results return.")),
        Entry<MessageExample>(typeof(BzsMessage), "message", "Message", DemoCatalogDestinations.Feedback, "toast",
            new("消息", "Message"),
            new("显示错误提示", "Show an error"),
            new("在相关区域保留操作反馈，尤其是需要用户修正的问题。", "Keep feedback near the affected area, especially when someone needs to correct a problem."),
            new("Severity 决定状态提示。Title 和 ChildContent 分别提供摘要和具体原因。", "Severity conveys the state. Title and ChildContent supply a summary and details."),
            new("在文字中写明结果。不要仅通过颜色表达成功或失败，也不要强行移动焦点。", "State the outcome in text. Avoid colour-only messages and unnecessary focus movement.")),
        Entry<ProgressExample>(typeof(BzsProgress), "progress", "Progress", DemoCatalogDestinations.Feedback, "task-status",
            new("进度", "Progress"),
            new("使用不确定进度", "Use indeterminate progress"),
            new("已知工作量时显示比例，等待服务响应时保留任务名称。", "Show progress for a known workload. Keep the task name while waiting for a service."),
            new("Value 为 null 时无法计算比例。Minimum 和 Maximum 指定范围，ShowValue 显示读数。", "A null Value leaves progress indeterminate. Minimum and Maximum set the range. ShowValue displays the reading."),
            new("Label 提供进度名称。进度条由任务驱动，无需键盘操作。", "Label identifies the task. A progress bar follows work and has no keyboard action.")),
        Entry<SkeletonExample>(typeof(BzsSkeleton), "skeleton", "Status", DemoCatalogDestinations.Feedback, "progress",
            new("骨架屏", "Skeleton"),
            new("使用圆形占位", "Use a circular placeholder"),
            new("为等待加载的头像或文字保留空间。", "Reserve space while an avatar or text loads."),
            new("Shape 决定形状，Size 设置相对大小。Animated 可关闭过渡动画。", "Shape chooses the outline. Size sets its scale. Animated can turn off motion."),
            new("占位图对辅助技术隐藏。内容区用 aria-busy 标明忙碌，另用状态文字说明进度。", "The placeholder is hidden from assistive technology. Use aria-busy on the region and a separate text status.")),
    ];
}
