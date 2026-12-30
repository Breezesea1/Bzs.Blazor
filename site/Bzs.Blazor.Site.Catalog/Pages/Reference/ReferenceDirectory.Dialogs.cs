using Bzs.Blazor.Site.Client.Examples;
using Bzs.Blazor.Effects;

namespace Bzs.Blazor.Site.Client;

internal static partial class ReferenceDirectory
{
    private static ReferenceEntry[] Dialogs() =>
    [
        Entry<DialogExample>(typeof(BzsDialog), "dialog", "Dialog", DemoCatalogDestinations.Overlays, "confirmation",
            new("对话框", "Dialog"),
            new("禁用点击背景关闭", "Require explicit dismissal"),
            new("在不中断当前工作流的情况下处理简短任务。", "Handle a short task without navigating away from the current work."),
            new("Title 为窗口命名。OpenChanged 向父级请求关闭，FooterContent 负责底部操作。", "Title names the dialog. OpenChanged asks the parent to close it. Put actions in FooterContent."),
            new("打开后使用 Tab 在模态窗口内移动。Esc 返回开启按钮，关闭时保留未提交的草稿。", "Tab within the open modal. Escape returns to the opener. Retain the draft when dismissed.")),
        Entry<DrawerExample>(typeof(BzsDrawer), "drawer", "Dialog", DemoCatalogDestinations.Overlays, "dialog",
            new("抽屉", "Drawer"),
            new("从底部打开", "Open from the bottom"),
            new("在当前页面边缘展示次要内容，方便返回原来的工作。", "Present supporting content at the page edge and let visitors return to their work."),
            new("Placement 指定打开位置。绑定 Open 接受关闭事件，用 Title 清楚标识内容。", "Placement selects the edge. Bind Open to accept dismissal and use Title to name the content."),
            new("使用 Tab 依次访问操作。按 Esc 收起抽屉，焦点应返回仍在页面中的开启按钮。", "Tab between actions. Escape dismisses the drawer and returns focus to its opener if still present.")),
        Entry<OverlayHostExample>(typeof(BzsOverlayHost), "overlay-host", "Dialog", DemoCatalogDestinations.Overlays, "toast",
            new("浮层宿主", "Overlay host"),
            new("使用警告级别", "Show a warning"),
            new("将服务创建的消息和对话框呈现在同一个交互根中。", "Render service-created notifications and dialogs in the same interactive root."),
            new("注册 AddBzsBlazor 后，在共享服务作用域中放置一个 BzsOverlayHost。使用注入的服务提出请求。", "Register AddBzsBlazor and mount one BzsOverlayHost in the shared service scope. Send requests through the injected services."),
            new("普通通知应保持当前输入焦点。对话框关闭后，焦点返回发起操作的位置。", "A toast should leave input focus alone. When a dialog closes, focus returns to the initiating control.")),
        Entry<ConfirmationExample>(typeof(BzsConfirmation), "confirmation", "Dialog", DemoCatalogDestinations.Overlays, "dialog",
            new("确认操作", "Confirmation"),
            new("使用危险操作颜色", "Use a destructive colour"),
            new("在执行重要命令之前请求明确决定，取消或关闭均保留原数据。", "Ask for a decision before a consequential command. Cancellation and dismissal leave data intact."),
            new("通过 IBzsDialogService.ConfirmAsync 打开 BzsConfirmation。Options 包含标题、说明、确认文案和颜色。只接受已完成且值为 true 的结果。", "Open BzsConfirmation through IBzsDialogService.ConfirmAsync. Options supplies the title, message, verb and colour. Proceed only on a completed true result."),
            new("焦点先到取消按钮。按 Esc 退出，按 Tab 移到确认按钮后再按回车。", "Cancel gets initial focus. Escape dismisses. Tab to the confirm button and press Enter to proceed.")),
        Entry<ToastExample>(typeof(BzsToast), "toast", "Toast", DemoCatalogDestinations.Feedback, "notification-center",
            new("短时通知", "Toast"),
            new("使用成功提示", "Show success"),
            new("以短消息提示当前操作的结果。需要保留历史时使用通知服务。", "Show a short result for the current action. Use the notification service for retained history."),
            new("Toast 接收不可变的 BzsToastSnapshot。直接呈现时由应用处理 DismissRequested；服务场景由宿主管理队列与计时。", "Toast takes an immutable BzsToastSnapshot. Handle DismissRequested when rendering directly. A service host manages queuing and timing."),
            new("通知不应主动抢焦点。为关闭操作提供明确名称，并允许用户用键盘关闭。", "Leave focus in place. Give dismissal a clear name and allow keyboard activation.")),
        Entry<NotificationCenterExample>(typeof(BzsNotificationCenter), "notification-center", "Notifications", DemoCatalogDestinations.Feedback, "toast",
            new("通知中心", "Notification centre"),
            new("仅显示短时通知", "Show transient messages only"),
            new("让用户稍后查阅通知，兼顾需要留存和只需短暂提示的消息。", "Let people revisit notices while keeping transient messages out of history when appropriate."),
            new("通过 Title 命名历史列表。IBzsToastService 发送的消息由 KeepInHistory 决定是否保留。", "Use Title to name the history. KeepInHistory decides whether a message sent by IBzsToastService is retained."),
            new("用回车展开通知，再用 Tab 访问已读和清除命令。保留可读的消息正文。", "Press Enter to expand notifications. Tab to read and clear commands. Keep message text descriptive.")),
        Entry<TaskStatusExample>(typeof(BzsTaskStatus), "task-status", "TaskStatus", DemoCatalogDestinations.Feedback, "progress",
            new("任务状态", "Task status"),
            new("使用自定义重试文字", "Customise the retry label"),
            new("说明异步任务的结果，在失败后提供重试并显示最终结果。", "Explain the outcome of asynchronous work, offer retry on failure and display the final result."),
            new("应用控制 State，通过 RetryRequested 发起新尝试。ResultContent 在成功后显示。", "The app controls State. RetryRequested starts another attempt. ResultContent appears on success."),
            new("使用 Tab 到达重试命令，按回车运行。等待时不应连续提交。", "Tab to the retry command and press Enter. Avoid repeated submissions while waiting.")),
        Entry<OpticalBackgroundExample>(typeof(BzsOpticalBackground), "optical-background", "Optics", DemoCatalogDestinations.MaterialLab, "surface",
            new("光学背景", "Optical background"),
            new("撤除背景源", "Withdraw the source"),
            new("为透明表面显式提供可采样的背景。移除背景时仍可使用前景表单。", "Supply an explicit source for transparent surfaces. Keep foreground controls usable if the source disappears."),
            new("Source 接受渐变、可读取的图像或发布帧的画布。ChildContent 中的表面共享同一来源。", "Source accepts a gradient, a readable image or a canvas that publishes frames. Child surfaces share the source."),
            new("在字段里输入内容再切换背景源。降级时保留输入，任何操作都不依赖折射效果。", "Type in the field and toggle the source. A fallback preserves the draft. No action depends on refraction.")),
    ];
}
