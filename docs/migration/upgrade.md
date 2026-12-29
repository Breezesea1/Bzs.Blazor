# 从 0.7.0 升级 / Upgrade from 0.7.0

本指南覆盖 0.7.0 到 0.10.0-preview.1 的迁移。先备份包引用、代码和应用自己的主题、查询、选中项及列配置。选择包后迁移外观和表格绑定，再将转换后的配置写入独立版本。确认视图可恢复后切换，回退时一起恢复旧包、调用代码和旧配置。 [本地演练](../../scripts/upgrade-consumer/README.md)

This guide covers the move from 0.7.0 to 0.10.0-preview.1. Back up your package references, code, and application-owned theme, query, selection and column settings. Choose your packages, migrate appearance and grid bindings, and write the converted settings under a new version. Switch after checking that the view restores. For rollback, restore the old packages, callers and saved settings together. [Local rehearsal](../../scripts/upgrade-consumer/README.md)

## 包和外观 / Packages and appearance

| 用途 / Need | 迁移 | Replacement |
| --- | --- | --- |
| 控件、表单、表格、玻璃材质和交互光 / Controls, forms, grids, glass and Interaction Light | 继续使用 `Bzs.Blazor`。光学玻璃和光学背景也在核心包中。 | Keep `Bzs.Blazor`. Optical glass and Optical Background are also part of core. |
| 创意特效 / Creative Effects | 添加同版本 `Bzs.Blazor.Effects` 并导入 `Bzs.Blazor.Effects`。效果资源随包提供并按需加载。 | Add the matching `Bzs.Blazor.Effects` package and import `Bzs.Blazor.Effects`. Its effect assets ship locally and load on demand. |
| 外观类型和旧主题 / Appearance types and the old theme | 按映射表转换尺寸、严重度、密度、危险操作、表面层级，以及颜色、形状、深度、字体记录和 CSS 覆盖。 | Translate sizes, severity, density, destructive actions, surface depth, theme colour, shape, depth and typography records, and CSS overrides using the appearance mappings. |

每个渲染组件的 .NET 10 项目都要引用相应的包，包括使用 Interactive WebAssembly 或 Interactive Auto 的客户端项目。保留各交互宿主中的 `AddBzsBlazor()` 和核心本地样式 `/_content/Bzs.Blazor/bzs.blazor.css`，重新编译所有调用项目。使用本地演练来构建并安装此次预览包。 [安装](installation.md) · [外观变更与旧值映射](appearance.md) · [包拆分 ADR](../adr/0043-ship-creative-effects-as-an-optional-package.md)

Reference the appropriate packages in every .NET 10 project that renders the components, including a client project for Interactive WebAssembly or Interactive Auto. Keep `AddBzsBlazor()` in each interactive host and the core stylesheet at `/_content/Bzs.Blazor/bzs.blazor.css`, then rebuild each caller. Use the local rehearsal to build and install this preview. [Installation](installation.md) · [Appearance and saved values](appearance.md) · [Package split ADR](../adr/0043-ship-creative-effects-as-an-optional-package.md)

## 表格绑定 / Grid bindings

`BzsDataGrid<TItem>` 将查询、选择和布局分别交给应用控制。每个回调只提出该组的新值。接受时把新值传回组件，拒绝时继续传入原值。无需保存某组时可以省略该组，简单表格仍可使用 `Items` 和类型化列。

`BzsDataGrid<TItem>` lets the application control query, selection and layout separately. Each callback proposes an update to its own group. Pass back the proposal to accept it or keep the previous value to decline it. Omit groups your application does not need to control. A simple grid still works with `Items` and typed columns.

| 0.7.0 参数和回调 / Parameters and callbacks | 迁移 | Replacement |
| --- | --- | --- |
| `Page`, `PageChanged`, `PageSize`, `PageSizeChanged` | 绑定 `Query` / `QueryChanged`。将从 1 开始的页码和每页条数写入 `BzsGridQuery.Page`、`PageSize`，一次接受整组。 | Bind `Query` / `QueryChanged`. Use the one-based `BzsGridQuery.Page` and `PageSize`, and accept them together. |
| `Sort`, `SortChanged`, `Sorts`, `SortsChanged` | 改用 `BzsGridQuery.Sorts`，按优先级排列。旧单列排序保存为一个元素，同时存在且冲突时先按应用规则裁决。 | Use `BzsGridQuery.Sorts` in priority order. Convert a single sort to a one-element list. Resolve conflicts between the old sort fields using application policy. |
| `Filters`, `FiltersChanged`, `SearchText`, `SearchTextChanged`, `ClientFiltering` | 将筛选和搜索迁入 `BzsGridQuery.Filters`、`SearchText`。移除 `ClientFiltering` 参数，本地 `Items` 应用接受的查询。之前若由应用在表格外筛选，按应用策略传入匹配记录或改用 `Provider`。 | Move filtering and search to `BzsGridQuery.Filters` and `SearchText`. Remove `ClientFiltering`. Local `Items` apply the accepted query. For application-side processing outside the grid, pass the matching records or implement a `Provider`. |
| `SelectionMode`, `SelectedItem`, `SelectedItemChanged`, `SelectedItems`, `SelectedItemsChanged` | 绑定 `Selection` / `SelectionChanged`。把旧 `BzsDataGridSelectionMode` 写入 `BzsGridSelection<TItem>.Mode`，记录写入 `Items`。空列表表示未选中，单选最多一项。配置稳定的 `ItemKey`。 | Bind `Selection` / `SelectionChanged`. Put the existing `BzsDataGridSelectionMode` in `BzsGridSelection<TItem>.Mode` and selected records in `Items`. An empty list clears selection and single mode takes at most one item. Supply a stable `ItemKey`. |
| `HiddenColumnKeys`, `HiddenColumnKeysChanged`, `ColumnResized`, `BzsDataGridColumnResizeEventArgs` | 绑定 `Layout` / `LayoutChanged`。用 `BzsGridColumnLayout` 的 `visible: false` 构造参数表示隐藏键。旧调整事件的 `ColumnKey` 和 `Width` 改为读取建议布局中按键覆盖的宽度。 | Bind `Layout` / `LayoutChanged`. Represent each hidden key with a `BzsGridColumnLayout` constructed with `visible: false`. For the old resize event's `ColumnKey` and `Width`, inspect keyed width overrides in the proposed layout. |
| `Density` (`BzsDataGridDensity`) | 用 `BzsDensity.Compact` 或 `BzsDensity.Comfortable` 迁移固定密度。省略时继承主题作用域。 | Translate an explicit density to `BzsDensity.Compact` or `BzsDensity.Comfortable`. Omit it to inherit from the theme scope. |

远端 `IBzsDataGridProvider<TItem>.GetItemsAsync` 仍接收 `BzsDataGridRequest` 和取消令牌。移除的是表格的单项 `Sort` 绑定，供 Provider 读取的 `BzsDataGridRequest.Sort` 和 `Sorts` 仍可用。手动构造请求时，保留原参数并按需传入新增的 `filterGroup`、`window`（均为可选参数）。`FilterGroup` 与搜索及列筛选以 AND 组合，`Window` 提供有序结果集中的零起点虚拟窗口。需要这些功能时，在 Provider 中执行相应语义。使用旧构造函数签名的已编译调用方需要重新编译。

`IBzsDataGridProvider<TItem>.GetItemsAsync` still receives a `BzsDataGridRequest` and cancellation token. The grid's single `Sort` binding was removed. Providers can still read `BzsDataGridRequest.Sort` and `Sorts`. When constructing a request yourself, retain the original arguments and supply the new optional `filterGroup` and `window` when needed. `FilterGroup` combines with search and column filters using AND. `Window` is a zero-based virtual window into the ordered results. Implement these semantics in your provider when using those features. Recompile callers built against the old constructor signature.

无需审核提议时，可直接使用 `@bind-Query`、`@bind-Selection` 和 `@bind-Layout`。需要审核时，可组合使用这些绑定和独立回调。本例接受查询和选中项，并在列布局中保护 `name`。 [表格绑定详解](grid.md) · [查询、选择和布局 ADR](../adr/0046-control-grid-query-selection-and-layout-independently.md)

Use `@bind-Query`, `@bind-Selection` and `@bind-Layout` for unconditional acceptance. Mix bindings with explicit handlers to enforce policy. This example accepts query and selection proposals and protects the `name` column in the layout. [Grid bindings](grid.md) · [Query, selection and layout ADR](../adr/0046-control-grid-query-selection-and-layout-independently.md)

```razor
<BzsDataGrid TItem="Report" Items="reports" ItemKey="report => report.Id"
             @bind-Query="query" @bind-Selection="selection"
             Layout="layout" LayoutChanged="ApplyLayout" ShowColumnChooser="true"
             Density="BzsDensity.Compact">
    <BzsDataGridColumn TItem="Report" Key="name" Title="Report" ValueSelector="report => report.Name" />
    <BzsDataGridColumn TItem="Report" Key="lead" Title="Lead" ValueSelector="report => report.Lead" />
</BzsDataGrid>

@code {
    private sealed record Report(int Id, string Name, string Lead);
    private readonly Report[] reports = [new(1, "Harbor", "Alicia"), new(2, "Inlet", "Noah")];
    private BzsGridQuery query = new(pageSize: 1);
    private BzsGridSelection<Report> selection = new(BzsDataGridSelectionMode.Multiple);
    private BzsGridLayout layout = new();

    private void ApplyLayout(BzsGridLayout proposed)
    {
        if (!proposed.Columns.Any(column => column.ColumnKey == "name" && column.Visible is false))
            layout = proposed;
    }
}
```

## 转换应用保存的配置 / Convert application-owned settings

| 旧数据 / Stored data | 迁移 | Conversion |
| --- | --- | --- |
| 外观 / Appearance | 根据旧字段解码旧枚举，把迁移后的名称写入新版本。为旧圆角、阴影和危险操作按用途选取新值。 | Decode old enums by field and write the new names under a new version. Choose the replacements for radius, shadow and destructive actions by role. |
| 查询 / Query | 把合法页码、每页条数、搜索、类型化筛选和排序读入 `BzsGridQuery`。将筛选和排序键映射到当前列，检查支持的条件、类型和权限。无效页码可按应用策略回到第 1 页。 | Read the valid page, page size, search, typed filters and sorts into `BzsGridQuery`. Map filter and sort keys to current columns. Check supported conditions, types and permissions. An invalid page can recover to page 1 under application policy. |
| 选中项 / Selection | 保存稳定的记录键和选择模式。恢复时重新读取当前有权访问的记录，清除不存在或无权访问的键，再构造 `BzsGridSelection<TItem>`。 | Store stable record keys and selection mode. On restore, resolve records the current user can access and drop missing or inaccessible keys before constructing `BzsGridSelection<TItem>`. |
| 列布局 / Layout | 按当前列键转换顺序及可见性、CSS 像素宽度、冻结位置的覆盖值。`BzsGridLayout.ColumnOrder` 中未指定的列随后按声明顺序排列，未设定的覆盖值沿用列声明。使用 `BzsDataGridColumnSticky.None` 显式取消冻结。 | Translate order, visibility, CSS pixel widths and frozen positions by current column key. Columns omitted from `BzsGridLayout.ColumnOrder` follow in declaration order. Omitted overrides use the column declaration. Use `BzsDataGridColumnSticky.None` to explicitly unfreeze a column. |

演练中的 `0.7.0` JSON 来自示例应用。它按下列顺序保存列，`hidden` 可选，原 `width` 是 CSS 像素数值。其他应用应按自己的旧格式转换。

The rehearsal uses this sample application's own `0.7.0` JSON. The list records column order, `hidden` is optional, and the old `width` is a numeric CSS pixel width. Adapt the conversion to your application's old schema.

```json
{
  "version": "0.7.0",
  "columns": [
    {"key": "owner", "width": 160},
    {"key": "retired", "hidden": true},
    {"key": "name", "width": 210}
  ]
}
```

将 `owner` 改名为 `lead`，跳过已下线的 `retired`，保留两列宽度以及 `lead`、`name` 的相对顺序。若已识别的列有 `hidden`，取反写入 `visible`；缺少该字段时保留列声明默认值。新列 `region` 使用声明默认值并排在显式顺序之后。样例转换结果如下。 [转换代码](../../scripts/package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeView.cs)

Rename `owner` to `lead`, skip the retired key, and preserve both widths and the relative order of `lead` and `name`. Invert a recognized column's `hidden` into `visible` when present. When absent, inherit the declaration's visibility. The new `region` column keeps its declaration defaults and follows the ordered keys. This is the sample's converted value. [Converter](../../scripts/package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeView.cs)

```csharp
var layout = new BzsGridLayout(
    [new BzsGridColumnLayout("lead", width: 160), new BzsGridColumnLayout("name", width: 210)],
    ["lead", "name"]);
var savedLayout = BzsGridViewSerializer.SerializeLayout(layout);
var restoredLayout = BzsGridViewSerializer.DeserializeLayout(savedLayout);
```

布局校验通过后，用 `SerializeLayout` 保存，用 `DeserializeLayout` 恢复。查询可单独用 `BzsGridViewSerializer.SerializeQuery` 和 `DeserializeQuery` 处理。新版序列化文档有自己的版本号，与应用的旧 `"0.7.0"` 记录分开。只把已接受的设置写入应用自己的存储，恢复布局时只更新布局绑定。

After validating the layout, use `SerializeLayout` and `DeserializeLayout` to save and restore it. Use `BzsGridViewSerializer.SerializeQuery` and `DeserializeQuery` for a separate query document. The serializer uses a new document version separate from the application's old `"0.7.0"` records. Store only accepted preferences, and update only the layout binding when restoring columns.

### 无法读取时恢复 / Recover when a saved view fails to load

示例忽略下线或未知列键。遇到未知版本、格式损坏、键缺失或为空、改名后重复、无效字段类型、宽度超出示例的 48–1600 CSS px 范围，或三列全被显式隐藏时，旧格式转换报 `FormatException`。应用应提示用户、保留原记录和上次可用布局。读取新版序列化文档时，也要处理 `JsonException`。没有可用布局且用户愿意重置时，以 `new BzsGridLayout()` 恢复列定义和顺序，然后验证并单独保存新格式。

The sample skips retired or unrecognized column keys. The legacy converter reports `FormatException` for an unknown version, malformed payload, missing or blank key, duplicate after renaming, wrong field type, width outside the sample's 48–1600 CSS px range, or all three columns explicitly hidden. Report the problem and retain the original record and last good layout. Handle `JsonException` when reading the new serialized documents. If no usable layout is available and the user chooses reset, use `new BzsGridLayout()` to restore declaration defaults and order, then validate and save under the new format.

## 验收与入口 / Verify the upgrade

按本地演练分别启动两个消费应用，检查旧界面的归档通知、选择和翻页，再检查新版描边危险操作、大头像、紧凑表格及三组提议的接受和拒绝。恢复迁移列及尝试加载未知版本后，页码和选择应保留。示例使用浅色主题，操作区覆盖为实色，表格沿用外层主题。 [演练命令](../../scripts/upgrade-consumer/README.md) · [消费应用源码](../../scripts/package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeWorkbench.razor)

Run the two consumers from the rehearsal. Check the legacy toast, row selection and paging, then the new outlined destructive action, large avatar, compact grid, and acceptance and rejection for all three groups. Paging and selection should survive layout restore and an unsupported-version attempt. The sample uses the light theme, with solid material scoped to the action area and the grid inheriting the outer theme. [Rehearsal commands](../../scripts/upgrade-consumer/README.md) · [Consumer source](../../scripts/package-consumer/Bzs.Blazor.Consumer/Components/Pages/UpgradeWorkbench.razor)

Demo Catalog 在 Getting Started 下提供 `/getting-started/upgrade`，可用语言切换查看中文和英文。

The Demo Catalog serves `/getting-started/upgrade` under Getting Started. Use the language switcher to read either Chinese or English. [Catalog route](../../samples/Bzs.Blazor.Demo/Bzs.Blazor.Demo.Catalog/Routes/UpgradeGuideRoute.razor)
