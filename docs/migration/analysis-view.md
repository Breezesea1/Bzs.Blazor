# Saved analysis view · 保存分析视图

## English

On first load, **Minimum amount** starts at **40** and the advanced condition is inactive. Choose **Apply condition** to use the entered amount. The status shows the amount in the applied query while you edit the field. **Clear all** makes the condition inactive again. In this example, **All query results** includes ID **6** on first load and after clearing the filters, and excludes it while the condition is active.

Open `/scenarios/analysis` in either Demo Catalog host. Choose **Restore saved example** to restore page 2 of a saved Grid Query and a Grid Layout. The query sorts by descending amount, then ascending ID. The layout displays **ID**, **Amount**, and **Item** in that order and hides **Note**.

1. At the saved minimum of **40**, page 2 shows IDs **3, 7**. Set **Minimum amount** to **100** and choose **Apply condition**. Page 1 shows **1, 5**. Page 2 shows **3, 4** and is the final page. ID 4 still matches the empty-note branch. A missing note differs from an empty string.
2. Choose **Save current view** to keep the accepted query and layout in the address. Back and Forward reopen earlier saved views. A shared link restores the same page, filters and columns. The language control keeps the saved documents in the link.
3. Restore the example, go to page 1 and select **Record 5**. Return to page 2 and Shift+click or press Shift+Space on **Record 7**. The accepted selection lists IDs **3, 5, 7**. The checkboxes keep their selection across pages.
4. Use the arrow keys to move between headers and cells. Home and End move within the row. Focus the Amount cell for Record 3, then press Ctrl+C or Command+C to copy `120.00`. If permission is declined, the grid reports the error and keeps focus on the cell. Allow clipboard access in the browser and repeat the shortcut.
5. On page 2 of the saved example, **Current page** downloads IDs **3, 7**. **All query results** downloads **1, 5, 3, 7, 2, 4** in query order. Both files contain **ID, Amount, Item** in the displayed layout order. The row scope comes from the CSV selector. The accepted selection remains available independently.

Use **Copy Razor** and place the result in a `.razor` component in an interactive Blazor app configured with [Bzs.Blazor](installation.md). The example embeds the same stock records and the current accepted query and layout. The Catalog uses a provider over those records. The copied component supplies them through `Items`, so it can use the same public grid features with its own local data.

Keep `BzsGridQuery`, `BzsGridLayout`, and `BzsGridSelection<TItem>` in application state. Bind or assign each corresponding `Changed` callback independently. Use a stable `ItemKey`, especially with providers that return fresh record instances. Set `RangeSelection`, `KeyboardNavigation`, and `ShowCsvExport` to enable the relevant controls. For provider-backed data, implement `IBzsDataGridRangeProvider<TItem>` and `IBzsDataGridExportProvider<TItem>` to support ranges and exports beyond the current page.

Persist the query and layout through `BzsGridViewSerializer`. The example uses its separate version 1 documents in `viewQuery` and `viewLayout`. It validates both before replacing accepted settings and reports malformed or unsupported links. Selections belong to the current session. When refining a condition, build a single `BzsGridQuery` with page 1 and keep the page size, search, column filters, and sorts.

## 简体中文

首次打开时，**最低金额** 默认为 **40**，高级条件处于未启用状态。选择 **应用条件** 后，表格才会使用输入的金额。编辑期间，状态仍显示已应用查询中的金额。选择 **全部清除** 后，高级条件恢复为未启用。在此示例中，首次打开或清除筛选条件后，导出的 **全部查询结果** 包含 ID **6**；高级条件启用时则排除该记录。

在任一演示目录宿主中打开 `/scenarios/analysis`。选择 **恢复示例视图**，即可恢复已保存的表格查询第 2 页和列布局。查询先按金额降序、再按 ID 升序排列。布局依次显示 **ID、金额、物品**，并隐藏 **备注**。

1. 保存的最低金额为 **40**，第 2 页显示 ID **3、7**。把 **最低金额** 改为 **100**，然后选择 **应用条件**。第 1 页显示 **1、5**，第 2 页为最后一页，显示 **3、4**。ID 4 仍满足备注为空字符串的条件。缺失的备注与空字符串是不同的值。
2. 选择 **保存当前视图**，将已接受的查询和布局写入当前地址。使用浏览器的后退和前进按钮可打开此前保存的视图。共享链接可恢复相同的页码、筛选条件和列。切换语言时，链接会保留已保存的设置。
3. 恢复示例，回到第 1 页并选择 **记录 5**。返回第 2 页，按住 Shift 点击 **记录 7**，或在该复选框上按 Shift+空格。当前接受的选择显示 ID **3、5、7**，翻页后相应的复选框仍保持选中。
4. 使用方向键在表头和单元格之间移动。Home 和 End 在当前行内跳转。聚焦记录 3 的金额单元格，按 Ctrl+C 或 Command+C 复制 `120.00`。如果浏览器拒绝剪贴板访问，表格会显示错误，并将焦点保留在该单元格。允许剪贴板访问后可再次按快捷键。
5. 在保存示例的第 2 页，选择 **当前页** 可下载 ID **3、7**。选择 **全部查询结果** 可按查询顺序下载 **1、5、3、7、2、4**。两个文件都按当前布局顺序包含 **ID、金额、物品**。CSV 范围由下拉框决定，跨页选择可单独使用。

选择 **复制 Razor**，将代码粘贴到已配置 [Bzs.Blazor](installation.md) 的交互式 Blazor 应用中的 `.razor` 组件。代码包含相同的库存记录，以及当前已接受的查询和布局。演示目录通过数据提供程序读取这些记录。复制的组件通过 `Items` 使用本地数据，即可复现表格交互。

在应用状态中保存 `BzsGridQuery`、`BzsGridLayout` 和 `BzsGridSelection<TItem>`。分别绑定或处理对应的 `Changed` 回调。使用稳定的 `ItemKey`，确保提供程序返回新的记录实例后仍能识别同一行。通过 `RangeSelection`、`KeyboardNavigation` 和 `ShowCsvExport` 启用对应功能。数据提供程序可实现 `IBzsDataGridRangeProvider<TItem>` 和 `IBzsDataGridExportProvider<TItem>`，以支持跨页范围和完整查询导出。

使用 `BzsGridViewSerializer` 持久化查询和布局。示例通过 `viewQuery` 和 `viewLayout` 保存两个独立的版本 1 文档，同时验证两份设置后才替换已接受的值。格式错误或版本不受支持时会显示错误。所选记录保留在当前会话中。调整条件时，构造一个页码为 1 的 `BzsGridQuery`，并保留分页大小、搜索词、列筛选条件和排序。

[DataGrid workflow reference · 表格工作流参考](grid-workflows.md)
