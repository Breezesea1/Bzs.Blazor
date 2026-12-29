# Guided workspace · 工作区

## English

Open `/scenarios/workspace` in either Demo Catalog host. Enter a fictional handoff note under **Prepare**. Choose **Continue** for standard review or open **Other actions** and choose **Request specialist review**. Either command advances to **Review** and reports the chosen review path. Continue from **Review** to mark the handoff **Ready**. The stepper lets you revisit reached steps.

Select a piece of equipment while reviewing the handoff. Expand **Record details** for its asset ID, owner, and spare-battery count. Open **Event history** to read the selected record's events from oldest to newest. Changing the record, opening a section, and resizing the panes preserve the note and workflow progress for the current visit.

Drag the divider or focus it and press the arrow keys along the resize axis. Home and End jump to the 30% and 70% limits. The **Pane layout** setting offers automatic, side-by-side, and stacked arrangements. Automatic uses stacked panes on a narrow viewport. **Keyboard resize step** sets the arrow-key increment to 5 or 10 percentage points.

Use **Copy Razor** to take a complete component to an interactive app configured with [Bzs.Blazor](installation.md). The code starts with the current arrangement, accepted pane share, and keyboard increment and includes the fictional records and commands in the active language. The copied component starts a fresh handoff.

Keep accepted sizing in `BzsSplitter.FirstPaneSize`, progression in `BzsStepper.CurrentId` and `CompletedIds`, and inspection visibility in `BzsAccordion.ExpandedIds`. Bind each piece of interactive state independently. Use `BzsSplitButton.PrimaryClick` for the normal command and `BzsMenuItem.Activated` for each alternative. Supply stable identifiers for steps, accordion sections, and records.

## 简体中文

在任一演示目录宿主中打开 `/scenarios/workspace`。在 **准备** 步骤填写一条虚构的交接备注。选择 **继续** 申请常规审核，或打开 **其他操作** 后选择 **申请专项审核**。两种操作都会进入 **审核** 步骤，并报告所选的审核方式。在 **审核** 步骤选择 **继续**，交接即进入 **就绪** 状态。步骤器可返回已到达的步骤。

在审核时选择一条设备记录。展开 **记录详情** 查看资产编号、负责小组和备用电池数量。展开 **事件记录**，按时间从早到晚阅读所选记录的事件。切换记录、展开内容和调整窗格都会保留本次访问的备注和进度。

拖动分隔线可调整窗格。也可用键盘聚焦分隔线，再沿调整方向按方向键。Home 和 End 分别跳至 30% 和 70% 的边界。**窗格布局** 支持自动、左右排列和上下排列。自动模式在窄视口会将窗格上下排列。通过 **键盘调整幅度** 可将方向键的调整量设为 5 或 10 个百分点。

选择 **复制 Razor**，即可将完整组件复制到已配置 [Bzs.Blazor](installation.md) 的交互式应用。示例以当前布局、已接受的窗格比例和键盘调整幅度启动，并包含当前语言的虚构记录和操作。复制的组件从一项新的交接开始。

通过 `BzsSplitter.FirstPaneSize` 保存已接受的窗格比例，通过 `BzsStepper.CurrentId` 和 `CompletedIds` 保存步骤进度，通过 `BzsAccordion.ExpandedIds` 保存检查区域的展开状态。分别绑定这些状态。主要操作使用 `BzsSplitButton.PrimaryClick`，备选操作使用各自的 `BzsMenuItem.Activated`。为步骤、折叠区和记录提供稳定的标识符。
