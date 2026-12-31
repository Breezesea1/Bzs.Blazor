namespace Bzs.Blazor.Site.Client;

internal sealed record DemoLocalizedText(string English, string Chinese)
{
    public string Resolve(bool isChinese) => isChinese ? Chinese : English;
}

internal sealed record DemoReleaseSection(
    DemoLocalizedText Heading,
    IReadOnlyList<DemoLocalizedText> Items);

internal sealed record DemoReleaseEntry(
    string Id,
    string Version,
    DateTimeOffset PublishedAt,
    DemoLocalizedText Status,
    DemoLocalizedText Title,
    DemoLocalizedText Summary,
    IReadOnlyList<DemoLocalizedText> Highlights,
    IReadOnlyList<DemoReleaseSection> Sections,
    DemoLocalizedText Compatibility);

internal static class DemoReleaseCatalog
{
    public static IReadOnlyList<DemoReleaseEntry> All { get; } =
    [
        new(
            "v0.10.1",
            "0.10.1",
            new DateTimeOffset(2026, 12, 31, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Maintenance release", "维护版本"),
            new DemoLocalizedText("Glass selection states and DataGrid fixes", "玻璃选中态与表格单选修复"),
            new DemoLocalizedText(
                "Menus, pickers and grid controls share pointer reflections and press feedback. DataGrid single selection now works reliably in WebAssembly and Auto.",
                "菜单、选择器和表格控件统一跟随光与按压反馈，修复 WebAssembly 和 Auto 模式下表格单选可能失效的问题。"),
            [
                new DemoLocalizedText(
                    "Tinted glass marks the current choice while keyboard focus keeps a visible ring.",
                    "用玻璃底色标识当前选项，键盘焦点保留清晰轮廓。"),
                new DemoLocalizedText(
                    "Grid filters and page size menus inherit the surrounding material.",
                    "列筛选和每页行数菜单继承所在区域的材质。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Forms and navigation", "表单与导航"),
                    [
                        new DemoLocalizedText(
                            "A dot marks today in the calendar. Menu items, suggestions and steps respond to pointer movement and presses.",
                            "日历用圆点标记今天。菜单项、自动完成建议与步骤条响应指针移动和按压。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("DataGrid selection", "表格选择"),
                    [
                        new DemoLocalizedText(
                            "Radio buttons and row highlights stay in sync when the parent accepts or rejects a selection change.",
                            "父组件接受或拒绝选择变更时，单选框与行高亮保持一致。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Update directly from 0.10.0. If you use Bzs.Blazor.Effects, update both packages to 0.10.1.",
                "可从 0.10.0 直接升级。使用 Bzs.Blazor.Effects 时，请将两个包同步更新到 0.10.1。")),
        new(
            "v0.10.0",
            "0.10.0",
            new DateTimeOffset(2026, 12, 30, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Stable release", "正式版"),
            new DemoLocalizedText(
                "Layered glass, unified Mica surfaces, and Effects",
                "分层玻璃、统一 Mica 表面与可选特效包"),
            new DemoLocalizedText(
                "Install Bzs.Blazor 0.10.0 and optional Bzs.Blazor.Effects 0.10.0 from NuGet.org with unified Mica glass surfaces, interaction light, 2px focus rings, scoped appearance, and independent DataGrid controls.",
                "从 NuGet.org 安装 Bzs.Blazor 0.10.0 及可选的 Bzs.Blazor.Effects 0.10.0，带来统一 Mica 玻璃表面、共享交互光、2px 焦点环、分区外观与独立的 DataGrid 状态控制。"),
            [
                new DemoLocalizedText(
                    "Standardize 1px glass edges, recessed field focus states, interaction light, and 2px focus rings across components.",
                    "全组件统一 1px 玻璃细边、内嵌输入框聚焦态、共享交互光与 2px 焦点环。"),
                new DemoLocalizedText(
                    "Compose appearance by region with BzsThemeScope while inheriting surrounding brand colours.",
                    "通过 BzsThemeScope 按区域组合外观，保留从应用继承的品牌色。"),
                new DemoLocalizedText(
                    "Control DataGrid query, selection, and column layout independently with refreshed CI Linux visual baselines.",
                    "独立控制表格查询、选择与列布局，并完成固定 CI Linux 视觉基线刷新。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Packages", "包"),
                    [
                        new DemoLocalizedText(
                            "Both Bzs.Blazor 0.10.0 and the optional Bzs.Blazor.Effects 0.10.0 package are published together with symbols on NuGet.org.",
                            "核心包 Bzs.Blazor 0.10.0 与可选特效包 Bzs.Blazor.Effects 0.10.0 及其符号包均通过 NuGet.org 同步发布。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Visual system & DataGrid", "视觉系统与数据表格"),
                    [
                        new DemoLocalizedText(
                            "Fixes focus restoration and popover dismissal timing races verified across Chromium, Firefox, WebKit, Chrome, and Edge, and preserves drafts across equivalent comparers.",
                            "修复 Chromium、Firefox、WebKit、Chrome 与 Edge 验证中的焦点恢复与弹窗关闭竞态，并在等价 comparer 下保留表格草稿。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Contains breaking changes from 0.7.0 and 0.9.x. Review the migration guide and back up saved views before switching bindings.",
                "相比 0.7.0 与 0.9.x 包含破坏性变更。切换绑定前请参阅迁移指南并备份已保存的视图。")),
        new(
            "v0.10.0-preview.1",
            "0.10.0-preview.1",
            new DateTimeOffset(2026, 12, 29, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Preview release", "预览版"),
            new DemoLocalizedText("Layered glass and independent grid views", "分层玻璃与独立的表格视图"),
            new DemoLocalizedText(
                "Install the core preview from NuGet.org for standard controls and optical rendering.",
                "从 NuGet.org 安装核心预览版，使用标准控件和光学渲染。"),
            [
                new DemoLocalizedText("Choose appearance by region and keep inherited brand colours.",
                    "按区域选择外观，保留从应用继承的品牌色。"),
                new DemoLocalizedText("Accept grid queries, selection and column layout independently.",
                    "独立接收表格查询、选择和列布局的变更。"),
            ],
            [
                new DemoReleaseSection(new DemoLocalizedText("Packages", "包"),
                [
                    new DemoLocalizedText(
                        "For creative effects, build the matching Bzs.Blazor.Effects preview locally.",
                        "使用创意特效时，请在本地构建同版本的 Bzs.Blazor.Effects 预览包。"),
                ]),
            ],
            new DemoLocalizedText(
                "Breaking preview. Migrate saved views in the application before switching bindings.",
                "此预览版包含破坏性变更。切换绑定前，请在应用中迁移已保存的视图。")),
        new(
            "v0.9.3",
            "0.9.3",
            new DateTimeOffset(2026, 10, 11, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Maintenance release", "维护版本"),
            new DemoLocalizedText(
                "Enter waits for the suggestions",
                "回车键等待建议加载"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.9.3 makes BzsAutocomplete ignore Enter while a suggestion request is still in flight. Pressing Enter during a slow or debounced load used to commit the typed query against an empty option list, which surfaced a \"must match a suggestion\" validation error for text the user had not finished choosing.",
                "Bzs.Blazor 0.9.3 让 BzsAutocomplete 在建议请求尚未返回时忽略回车键。在加载缓慢或经过防抖时按下回车，过去会用空的候选列表去校验用户输入的查询，从而对尚未选完的文本报出“必须匹配某个建议”的校验错误。"),
            [
                new DemoLocalizedText(
                    "Both entry points are guarded: the closed-panel path that commits the typed query directly, and the open-panel path that fell through to a raw-text commit whenever no suggestion was active.",
                    "两个入口都加了守卫：面板关闭时直接提交输入文本的路径，以及面板打开但在没有任何激活项时落到原始文本提交的路径。"),
                new DemoLocalizedText(
                    "Selection itself is unchanged. Enter still commits the active suggestion once suggestions have loaded, and strict mode still rejects genuinely unmatched text after the list has settled — only the in-flight window differs.",
                    "选择行为本身不变。建议加载完成后回车依然提交当前激活项，严格模式在列表稳定后依然拒绝确实无法匹配的文本——差异仅限请求进行中的那个窗口。"),
                new DemoLocalizedText(
                    "The defect was found when a timing-sensitive unit test failed the 0.9.2 publication gate twice; that test is now deterministic, and a new unit test pins the ignored-Enter behaviour.",
                    "该缺陷是在一个时序敏感的单测两次让 0.9.2 发布门禁失败时暴露的；该测试现已改为确定性，并新增一个单测锁定“加载中忽略回车”的行为。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Autocomplete", "自动完成"),
                    [
                        new DemoLocalizedText(
                            "A user who types and immediately presses Enter — a common pattern when the suggestion list is slow or still inside its debounce window — no longer sees a validation error appear under the field before any suggestion could have been chosen.",
                            "用户输入后立刻按下回车——在建议较慢或仍处于防抖窗口内时这是常见操作——不再出现“任何建议都还没来得及选，字段下方就冒出校验错误”的情况。"),
                        new DemoLocalizedText(
                            "No public API changed. The fix is confined to the internal key-down handling of the autocomplete, and the public API analyzer baseline is untouched.",
                            "公开 API 没有变化。修复仅限于自动完成组件内部的按键处理，公开 API 分析器基线未改动。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Non-breaking for consumers upgrading from 0.9.2. No public API changes; the only behavioural difference is that Enter during an in-flight suggestion request no longer produces a validation error, and the supported render modes and static SSR boundaries are unchanged.",
                "从 0.9.2 升级对使用方不构成破坏性变更。公开 API 无变化；唯一的行为差异是建议请求进行中按下回车不再产生校验错误，受支持的渲染模式与静态 SSR 边界不变。")),
        new(
            "v0.9.2",
            "0.9.2",
            new DateTimeOffset(2026, 10, 11, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Maintenance release", "维护版本"),
            new DemoLocalizedText(
                "Softer light-theme depth",
                "更柔和的浅色主题深度"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.9.2 recalibrates the built-in light theme raised, inset, and overlay shadow tokens — larger blur radii, lower opacities, and slightly wider offsets — so light surfaces read as softer and further back, with bzs.blazor.css and BzsTheme.cs changing in lockstep.",
                "Bzs.Blazor 0.9.2 重新校准内建浅色主题的 raised、inset 与 overlay 阴影 token：模糊半径更大、透明度更低、偏移略增，浅色表面因此更柔和、更像退后一层；bzs.blazor.css 与 BzsTheme.cs 同步修改。"),
            [
                new DemoLocalizedText(
                    "The raised shadow becomes 5px 7px 19px rgb(112 116 122 / 0.29) with a -5px -5px 14px highlight, the inset shadow becomes inset 2px 2px 9px rgb(112 116 122 / 0.3) with a 0.68 highlight, and the overlay shadow becomes 0 17px 34px rgb(45 48 54 / 0.2).",
                    "raised 阴影变为 5px 7px 19px rgb(112 116 122 / 0.29) 搭配 -5px -5px 14px 高光，inset 阴影变为 inset 2px 2px 9px rgb(112 116 122 / 0.3) 搭配 0.68 高光，overlay 阴影变为 0 17px 34px rgb(45 48 54 / 0.2)。"),
                new DemoLocalizedText(
                    "The focus ring token is untouched, so focus visibility keeps its current strength, and the dark scheme keeps its existing depth record.",
                    "焦点环 token 未改动，焦点可见性保持原有强度，深色方案沿用既有深度记录。"),
                new DemoLocalizedText(
                    "The drift gate and the custom-theme parity test stay green because the static stylesheet and the built-in theme record carry the same values.",
                    "由于静态样式表与内建主题记录携带相同的值，漂移门禁与自定义主题一致性测试保持绿色。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Theme system", "主题系统"),
                    [
                        new DemoLocalizedText(
                            "Light surfaces lose visual weight: blur radii grow by a few pixels, every opacity drops, and the raised and inset offsets spread by a pixel or two.",
                            "浅色表面减轻视觉重量：模糊半径增加数像素、透明度整体降低，raised 与 inset 偏移各扩散一两像素。"),
                        new DemoLocalizedText(
                            "A refresh dispatch confirmed the committed Linux baselines already match the pinned environment within the gate tolerance of eight channel levels per pixel and half a percent of pixels, so no baseline was recaptured.",
                            "一次刷新派发确认已提交的 Linux 基线在门禁容差（每像素八级通道差、千分之五的像素比例）内已经匹配钉定环境，因此没有重新采集基线。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Non-breaking for consumers upgrading from 0.9.1. No public API changes; consumer depth-token overrides still win, and the supported render modes and static SSR boundaries are unchanged.",
                "从 0.9.1 升级对使用方不构成破坏性变更。公开 API 无变化；使用方自己的深度 token 覆盖依然生效，受支持的渲染模式与静态 SSR 边界不变。")),
        new(
            "v0.9.1",
            "0.9.1",
            new DateTimeOffset(2026, 10, 11, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Maintenance release", "维护版本"),
            new DemoLocalizedText(
                "Overlays above the drawer, internal modules consolidated",
                "覆盖层越过抽屉，内部模块收敛"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.9.1 lifts anchored overlay panels into the browser top layer so an open navigation drawer can no longer cover a DataGrid column menu, and it consolidates the modal panel lifecycle, the overlay-owner protocol, and the severity, level, and size lookups behind shared internal modules.",
                "Bzs.Blazor 0.9.1 让锚定覆盖层面板进入浏览器顶层，打开着的导航抽屉不再能盖住 DataGrid 列菜单；同时把模态面板生命周期、覆盖层 owner 协议以及 severity、level、size 查表收敛到共享的内部模块。"),
            [
                new DemoLocalizedText(
                    "The shared anchored-overlay module already contained a top-layer path that required the panel to carry a popover attribute, but BzsPopover never rendered it, so the branch was unreachable and the panel z-index could not clear the sibling navigation drawer stacking context.",
                    "共享的锚定覆盖层模块本就带有顶层路径，但它要求面板带有 popover 属性，而 BzsPopover 从未渲染该属性，于是这条分支不可达，面板的 z-index 也就无法越过同级导航抽屉的层叠上下文。"),
                new DemoLocalizedText(
                    "BzsPopover now renders popover=manual on the panel, which activates the module existing show and hide pairs for every consumer: DataGrid column menus, Popover, Menu, Select, MultiSelect, and the date picker. Browsers without a usable Popover API keep the in-place fixed fallback.",
                    "BzsPopover 现在在面板上渲染 popover=manual，从而为所有使用方激活模块既有的显示与隐藏配对：DataGrid 列菜单、Popover、Menu、Select、MultiSelect 与日期选择器。不可用 Popover API 的浏览器仍走原地 fixed 回退。"),
                new DemoLocalizedText(
                    "Dialog and Drawer shared byte-identical lifecycle state and activation logic; an internal BzsModalPanelLifecycle owner now holds that bookkeeping, and both shells keep only markup, parameters, and public events.",
                    "Dialog 与 Drawer 此前共享逐字节相同的生命周期状态与激活逻辑；现在由内部 BzsModalPanelLifecycle owner 持有这些记账，两个外壳只保留标记、参数与公开事件。"),
                new DemoLocalizedText(
                    "Eight overlay owners each re-declared the anchored session protocol, including an attempt limit that had already drifted between them; the session now owns the limit, desired-state construction and validation, the browser-close policy, and disposal.",
                    "八个覆盖层 owner 各自重复声明锚定会话的协议，其中包括已经在它们之间漂移的尝试次数上限；现在由会话持有该上限、期望状态的构造与校验、浏览器关闭策略以及释放逻辑。"),
                new DemoLocalizedText(
                    "The severity mapping, the surface-level switch, and three size switches are single-sourced in internal modules, while the two public severity enums stay separate.",
                    "severity 映射、surface level 分支以及三处 size 分支各自收敛到内部模块，两个公开的 severity 枚举依旧保持独立。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Anchored overlays", "锚定覆盖层"),
                    [
                        new DemoLocalizedText(
                            "At an 800x1000 viewport the open drawer covered the left edge of the column filter input and the lower part of its panel; a browser test now opens the column menu beside the drawer and requires the filter input to stay reachable across its width before filtering the grid to a single row.",
                            "在 800x1000 视口下，打开着的抽屉会盖住列筛选输入框的左边缘以及面板下半部分；新的浏览器测试在抽屉旁打开列菜单，要求筛选输入框整条宽度都可命中，然后把表格筛选到只剩一行。"),
                        new DemoLocalizedText(
                            "Placement, appearance, dismissal, and focus behavior are unchanged; only the element that hosts the panel moved into the platform top layer.",
                            "定位、外观、关闭与焦点行为均未改变；改变的只是承载面板的元素进入了平台顶层。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Internal consolidation", "内部收敛"),
                    [
                        new DemoLocalizedText(
                            "The refactors add thirty focused tests for the consolidated lookups and six for the modal panel lifecycle owner, and they remove duplicated declarations from the component shells.",
                            "这些重构为收敛后的查表新增了三十个聚焦测试、为模态面板生命周期 owner 新增了六个，并从组件外壳中移除了重复声明。"),
                        new DemoLocalizedText(
                            "A new verification-tier guide and the architecture decision history document how a change is verified and why the anchored-overlay keydown registry proposal was rejected.",
                            "新增的验证分层指南与架构决策历史记录了变更如何验证，以及锚定覆盖层 keydown 注册表提案被否决的原因。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Non-breaking for consumers upgrading from 0.9.0. No public API changes; anchored panels keep their appearance, placement, dismissal, and focus behavior, and the refactors are internal.",
                "从 0.9.0 升级对使用方不构成破坏性变更。公开 API 无变化；锚定面板的外观、定位、关闭与焦点行为保持不变，重构均属内部。")),
        new(
            "v0.9.0",
            "0.9.0",
            new DateTimeOffset(2026, 10, 4, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Maintenance release", "维护版本"),
            new DemoLocalizedText(
                "Hardened wiring and lighter shadows",
                "加固的接线与更轻的阴影"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.9.0 keeps the toast live region mounted before the first toast, warns when a theme provider nests inside another, closes the theme token drift-gate blind spots, gives DataGrid resize handles real pixel semantics, and softens the built-in shadow depth tokens.",
                "Bzs.Blazor 0.9.0 让 toast 播报区域在第一条 toast 之前就保持挂载，在主题提供器嵌套时给出警告，补上主题 token 漂移门禁的盲区，让 DataGrid 拖柄报告真实的像素语义，并软化了内建的阴影 token。"),
            [
                new DemoLocalizedText(
                    "The overlay host always renders its toast region, so screen readers announce the first toast reliably; each toast keeps its own status and alert semantics.",
                    "覆盖层宿主始终渲染 toast 播报区域，屏幕阅读器可以可靠地播报第一条 toast；每条 toast 依旧保有自身的 status 与 alert 语义。"),
                new DemoLocalizedText(
                    "A nested BzsThemeProvider logs a once-per-instance development warning because an inner provider freezes the subtree theme against outer mode changes; nesting stays supported for intentional theme stages.",
                    "嵌套的 BzsThemeProvider 会在开发期给出每个实例一次的警告，因为内层提供器会把子树主题钉死、使其不再跟随外层模式变化；有意的主题舞台场景仍然受支持。"),
                new DemoLocalizedText(
                    "The token drift gate asserts exact token-name parity in both directions and compares BzsThemeCssBuilder output against the static stylesheet, so custom-theme scopes can never diverge from the built-in themes.",
                    "token 漂移门禁断言双向的精确 token 名称对等，并把 BzsThemeCssBuilder 的输出与静态样式表逐一比对，自定义主题作用域从此不可能与内建主题分叉。"),
                new DemoLocalizedText(
                    "DataGrid resize handles announce a pixel range anchored at the 48-pixel minimum, and the browser module maintains aria-valuenow and aria-valuemax from measured widths on every render, drag, and keyboard step.",
                    "DataGrid 拖柄播报以 48 像素最小值为起点的像素区间，浏览器模块在每次渲染、拖拽与键盘步进时用实测宽度维护 aria-valuenow 与 aria-valuemax。"),
                new DemoLocalizedText(
                    "The built-in shadow depth tokens soften: blur radii grow, opacities drop, raised and inset offsets stay put, and overlay offsets grow slightly, so surfaces communicate depth with less visual weight.",
                    "内建阴影深度 token 变软：模糊半径加大、透明度降低，raised 与 inset 的偏移不变，overlay 的偏移略增，表面用更轻的视觉重量传达深度。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Accessibility wiring", "可访问性接线"),
                    [
                        new DemoLocalizedText(
                            "Each toast already carried role=status or role=alert with aria-live; the fix is that the host section itself no longer mounts together with its first toast, which screen readers announced unreliably.",
                            "每条 toast 本就带有 role=status 或 role=alert 与 aria-live；修复点在于宿主区块不再与第一条 toast 一起挂载，此前屏幕阅读器对它的播报并不可靠。"),
                        new DemoLocalizedText(
                            "Resize handles advertised a 0-100 range with a column-position value while the browser module resized in pixels, so the announced value never moved; the shared pixel minimum now comes from the server and the module derives the announced bounds from measured widths.",
                            "拖柄此前播报 0–100 区间里的列位置值，而浏览器模块按像素调整宽度，播报值因此从不变化；共享的像素最小值现在由服务端声明，播报边界由模块从实测宽度推导。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Theme system", "主题系统"),
                    [
                        new DemoLocalizedText(
                            "The nesting warning is built on a public CascadedContext cascading parameter through which a provider observes the cascade it renders into.",
                            "嵌套警告构建在公开的 CascadedContext 级联参数之上，提供器经由它观察自己所渲染进的级联。"),
                        new DemoLocalizedText(
                            "The softened shadow tokens change in lockstep in bzs.blazor.css and BzsTheme.cs, and the visual baselines are refreshed from the pinned CI Linux environment.",
                            "软化后的阴影 token 在 bzs.blazor.css 与 BzsTheme.cs 中同步修改，视觉基线由钉定的 CI Linux 环境重新捕获。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Non-breaking for consumers upgrading from 0.8.0. The toast, warning, and drift-gate work is component-internal or diagnostic, the resize-handle change corrects an announced value without changing resize behavior, and BzsThemeProvider gains only the CascadedContext cascading parameter.",
                "从 0.8.0 升级对使用方不构成破坏性变更。toast、警告与漂移门禁的工作属于组件内部或诊断性质，拖柄变更只修正播报值而不改变调整行为，BzsThemeProvider 仅新增 CascadedContext 级联参数。")),
        new(
            "v0.8.0",
            "0.8.0",
            new DateTimeOffset(2026, 9, 29, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Maintenance release", "维护版本"),
            new DemoLocalizedText(
                "One route catalog and a pinned baseline environment",
                "统一的路由目录与钉定的基线环境"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.8.0 hardens the wiring around the components rather than the components themselves: shared Demo Catalog routes are declared once and registered with server endpoint routing, the Linux visual-baseline font environment becomes repository-owned, and non-Linux hosts stop comparing pixel baselines by default.",
                "Bzs.Blazor 0.8.0 加固的是组件周围的接线而非组件本身：共享的 Demo 目录路由只声明一次并同时注册到服务器端点路由，Linux 视觉基线的字体环境改为仓库自有，非 Linux 主机默认不再比较像素基线。"),
            [
                new DemoLocalizedText(
                    "A server host using endpoint routing resolves every shared catalog destination again: the catalog assembly is registered with MapRazorComponents alongside the Router scan.",
                    "使用端点路由的宿主重新解析每一个共享目录目的地：目录程序集在 Router 扫描之外同时注册到 MapRazorComponents。"),
                new DemoLocalizedText(
                    "Shared routes are declared once in the catalog, so the full and standalone hosts can no longer drift apart on a shared URL.",
                    "共享路由只在目录中声明一次，完整宿主与独立宿主不再可能在某个共享 URL 上分叉。"),
                new DemoLocalizedText(
                    "The Linux visual-baseline environment becomes repository-owned: a fontconfig pins the generic monospace family, and every workflow that captures or compares baselines installs it.",
                    "Linux 视觉基线环境改为仓库自有：一份 fontconfig 钉住 generic monospace 字族，所有捕获或比较基线的工作流都会安装它。"),
                new DemoLocalizedText(
                    "verify-release.ps1 skips the advisory pixel comparison on non-Linux hosts by default; the Linux CI visual jobs stay strict.",
                    "verify-release.ps1 在非 Linux 主机上默认跳过建议性的像素比较；Linux CI 的视觉作业保持严格。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Demo routing", "Demo 路由"),
                    [
                        new DemoLocalizedText(
                            "The shared route wrappers moved into Bzs.Blazor.Site.Catalog and both hosts take the catalog as an additional assembly; host-owned routes stay with their hosts.",
                            "共享路由包装器移入 Bzs.Blazor.Site.Catalog，两个宿主都把目录作为附加程序集接入；宿主自有路由留在各自宿主中。"),
                        new DemoLocalizedText(
                            "Route parity is locked by tests that name a destination and a culture and let the catalog's link seam supply the address.",
                            "路由对等由测试锁定：测试只指明目的地与语言，地址由目录的链接缝提供。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Visual baseline environment", "视觉基线环境"),
                    [
                        new DemoLocalizedText(
                            "Generic monospace is the one fontconfig family whose distribution default can silently change, so the repository-owned fontconfig pins it to the installed Noto and Liberation mono families and deliberately leaves sans-serif, system-ui, and the CJK fallback alone.",
                            "generic monospace 是 fontconfig 中唯一会被发行版默认静默改变的字族，仓库自有的 fontconfig 将其钉定为已安装的 Noto 与 Liberation 等宽字族，并有意不动 sans-serif、system-ui 与 CJK 回退。"),
                        new DemoLocalizedText(
                            "Three environment tests keep the fontconfig file and the install steps of all three workflows in lockstep, and an A/B run confirmed the pin changes no committed capture.",
                            "三个环境测试让 fontconfig 文件与三个工作流的安装步骤保持同步，一次 A/B 验证确认钉定不会改变任何已提交的捕获。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Internal cleanup", "内部清理"),
                    [
                        new DemoLocalizedText(
                            "Component-internal helpers live under Internal folders, dead DataGrid accessors are removed, and folder names still do not leak into the public namespace.",
                            "组件内部辅助类型归入 Internal 文件夹，无用的 DataGrid 访问器已移除，文件夹名称依旧不会泄漏进公共命名空间。"),
                        new DemoLocalizedText(
                            "No public parameter, event, provider contract, template, rendered interface, ARIA semantic, or form contract changes in this release.",
                            "本版本不改变任何公共参数、事件、提供器契约、模板、呈现接口、ARIA 语义或表单契约。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Non-breaking for consumers upgrading from 0.7.1. The routing work is Demo-owned and the baseline work is pipeline-owned; the reorganized helpers are internal and all public component contracts remain stable.",
                "从 0.7.1 升级对使用方不构成破坏性变更。路由工作属于 Demo，基线工作属于流水线；重组的辅助类型均为内部实现，所有公共组件契约保持稳定。")),
        new(
            "v0.7.1",
            "0.7.1",
            new DateTimeOffset(2026, 8, 30, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Patch release", "补丁版本"),
            new DemoLocalizedText(
                "Shared provider and option-list state",
                "共享提供器与选项列表状态"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.7.1 consolidates provider-call and option-list state behind shared internal modules, preserving public component contracts while improving cancellation, supersession, active-option reconciliation, and owner-policy coverage.",
                "Bzs.Blazor 0.7.1 将提供器调用与选项列表状态收进共享内部模块，在保留公共组件契约的同时，改进取消、取代、活动选项协调与所有者策略覆盖。"),
            [
                new DemoLocalizedText(
                    "Autocomplete and DataGrid share one Current Provider Call module for cancellation, supersession, stale-result suppression, explicit outcomes, and cleanup.",
                    "Autocomplete 与 DataGrid 共享 Current Provider Call 模块，统一处理取消、取代、过期结果抑制、显式结果与清理。"),
                new DemoLocalizedText(
                    "Select, MultiSelect, and Autocomplete share one generic Option List state module while keeping query, filtering, selection, and provider policy local to each owner.",
                    "Select、MultiSelect 与 Autocomplete 共享泛型 Option List 状态模块，同时将查询、筛选、选择与提供器策略保留在各自所有者中。"),
                new DemoLocalizedText(
                    "Open Select-family lists retain an enabled active option by identity across reordering and fall back predictably when it disappears or becomes disabled.",
                    "展开的 Select 家族列表在重排时按身份保留启用的活动选项，在选项消失或被禁用时可预测地回退。"),
                new DemoLocalizedText(
                    "Autocomplete clears stale suggestions before each new query or retry, starts at the first enabled result, and continues allowing duplicate values.",
                    "Autocomplete 在每次新查询或重试前清除过期建议，从第一个启用结果开始，并继续允许重复值。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Internal reliability", "内部可靠性"),
                    [
                        new DemoLocalizedText(
                            "Provider cancellation and supersession now have one implementation and one shared outcome model, including late-completion and disposal races.",
                            "提供器取消与取代现在由单一实现和共享结果模型负责，包括延迟完成与释放竞态。"),
                        new DemoLocalizedText(
                            "Owners submit explicit visible snapshots; the shared module does not read mutable owner fields or perform filtering.",
                            "所有者提交显式可见快照；共享模块不读取可变所有者字段，也不执行筛选。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Option-list behavior", "选项列表行为"),
                    [
                        new DemoLocalizedText(
                            "Select and MultiSelect retain the enabled active identity across open snapshot replacement, while their local search and selection policies remain unchanged.",
                            "Select 与 MultiSelect 在展开快照替换时保留启用的活动身份，同时保持本地搜索与选择策略不变。"),
                        new DemoLocalizedText(
                            "Autocomplete keeps duplicate suggestion values valid and deliberately starts each new provider result at its first enabled suggestion.",
                            "Autocomplete 继续允许重复建议值，并明确从每次新提供器结果的第一个启用建议开始。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Tests and compatibility", "测试与兼容性"),
                    [
                        new DemoLocalizedText(
                            "Regression tests cover provider races, shared keyboard transitions, owner search reset, MultiSelect Space policy, and duplicate suggestions.",
                            "回归测试覆盖提供器竞态、共享键盘转换、所有者搜索重置、MultiSelect 空格策略与重复建议。"),
                        new DemoLocalizedText(
                            "No public API, markup, ARIA, form, or render-mode behavior changes in this patch release.",
                            "本补丁版本不改变公共 API、标记、ARIA、表单或渲染模式行为。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Non-breaking for consumers upgrading from 0.7.0. The shared provider-call and option-list modules are internal, and all public component contracts remain stable.",
                "从 0.7.0 升级对使用方不构成破坏性变更。共享提供器调用与选项列表模块均为内部实现，所有公共组件契约保持稳定。")),
        new(
            "v0.7.0",
            "0.7.0",
            new DateTimeOffset(2026, 8, 29, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Feature release", "功能版本"),
            new DemoLocalizedText(
                "A border only where depth cannot carry the edge",
                "只有深度无法承担的边缘才画边框"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.7.0 settles whether a container should draw a border at all: depth-only surfaces stop painting an edge and trust their shadow, interior divisions move to a new --bzs-border-subtle token, and every surface that relies on depth alone regains an edge in forced-colors mode.",
                "Bzs.Blazor 0.7.0 解决了容器到底该不该画边框的问题：只占据深度层级的表面不再描边、转而信任阴影，内部分隔线改用新的 --bzs-border-subtle 令牌，而所有仅靠深度表达边界的表面在强制颜色模式下重新获得边缘。"),
            [
                new DemoLocalizedText(
                    "One rule governs every border: convey extent the fill cannot, delimit a detached surface, divide an already-delimited container, or report state — anything else relies on depth.",
                    "一条规则统辖所有边框：传达填充色无法表达的范围、界定脱离的表面、分割已被界定的容器、或报告状态——其余一律依赖深度。"),
                new DemoLocalizedText(
                    "Message cards keep only the severity stripe, so a message no longer looks bordered while the buttons beside it do not; toasts keep a full border because they float.",
                    "消息卡片只保留严重度色条，消息不再显得带框而旁边的按钮不带；通知保留完整边框，因为它是浮层。"),
                new DemoLocalizedText(
                    "The DataGrid's five ad-hoc color-mix border strengths collapse into --bzs-border-subtle, which also takes over grid rules, header and footer splits, dividers, and menu separators.",
                    "DataGrid 的五档临时 color-mix 边框强度收敛为 --bzs-border-subtle，它同时接管表格行列线、页眉页脚分隔线、分割线与菜单分隔符。"),
                new DemoLocalizedText(
                    "Every literal 1px border in the Demo Catalog becomes var(--bzs-border-width), so a consumer who thickens borders through the theme shape finally moves the demo too.",
                    "Demo 目录中所有写死的 1px 边框宽度都改为 var(--bzs-border-width)，通过主题形状加粗边框的使用方现在也能带动 Demo。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Public API", "公共 API"),
                    [
                        new DemoLocalizedText(
                            "BzsThemeColors gains a positional BorderSubtle member between Border and FocusRing — a breaking constructor and Deconstruct change accepted before 1.0, matching the Scrim precedent from 0.5.0.",
                            "BzsThemeColors 在 Border 与 FocusRing 之间新增按位置的 BorderSubtle 成员——这是在 1.0 之前被接受的构造函数与 Deconstruct 破坏性变更，与 0.5.0 的 Scrim 先例一致。"),
                        new DemoLocalizedText(
                            "No component parameter, event, markup, or ARIA change; the theme contrast gate now covers all five surface levels.",
                            "组件参数、事件、标记与 ARIA 均未变化；主题对比度门禁现已覆盖全部五个表面层级。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Accessibility and demo", "无障碍与 Demo"),
                    [
                        new DemoLocalizedText(
                            "Every surface that now relies on depth alone restores a forced-colors edge, closing a pre-existing gap where the toggle track could vanish in high-contrast mode.",
                            "所有现在仅靠深度表达边界的表面在强制颜色模式下恢复边缘，修复了开关轨道在高对比度模式下可能消失的既有缺口。"),
                        new DemoLocalizedText(
                            "The demo header's theme switch drops its hand-rolled border to match the language switcher, and the catalog's --demo-border and --layout-border aliases fall out entirely.",
                            "Demo 页头的主题切换器去掉手写边框以对齐语言切换器，目录的 --demo-border 与 --layout-border 别名随之移除。"),
                    ]),
            ],
            new DemoLocalizedText(
                "BzsThemeColors construction is the only breaking change: custom themes compiled against 0.6.0 must add BorderSubtle; BzsThemes.Default with { ... } callers are unaffected. Visually, seven of eleven committed baselines change — raised cards lose a hairline they no longer need.",
                "BzsThemeColors 的构造是唯一的破坏性变更：以 0.6.0 编译的自定义主题必须补充 BorderSubtle；使用 BzsThemes.Default with { ... } 的调用方不受影响。视觉上，11 张已提交基线中有 7 张变化——浮起卡片失去了不再需要的发丝线。")),
        new(
            "v0.6.0",
            "0.6.0",
            new DateTimeOffset(2026, 8, 29, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Feature release", "功能版本"),
            new DemoLocalizedText(
                "One anchored overlay for every floating surface",
                "所有浮动表面共用一套锚定浮层"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.6.0 finishes the anchored-overlay consolidation: Select, MultiSelect, and the date picker calendar now share the positioning, outside-interaction, and Escape handling that dialogs, drawers, menus, and tooltips already used, which retires their parallel state machines and most of their component JavaScript.",
                "Bzs.Blazor 0.6.0 完成锚定浮层的收敛：Select、MultiSelect 与日期选择日历现在共用对话框、抽屉、菜单和工具提示已在使用的定位、外部交互与 Escape 处理，从而移除了它们各自的平行状态机和大部分组件 JavaScript。"),
            [
                new DemoLocalizedText(
                    "Every anchored surface routes through one internal module, expressing its positioning facts as DOM contract attributes rather than carrying its own retry flags and version counters.",
                    "每个锚定表面都经由同一个内部模块，将定位事实表达为 DOM 契约属性，而不再各自持有重试标志与版本计数器。"),
                new DemoLocalizedText(
                    "The select-family controls share one option list state module, so open state, search text, and active-option keyboard handling are defined once instead of duplicated.",
                    "选择器家族的控件共享同一个选项列表状态模块，打开状态、搜索文本与活动选项的键盘处理只定义一次，不再重复。"),
                new DemoLocalizedText(
                    "The DataGrid's provider request lifecycle — queueing, supersession, failure retention, page correction, and cancellation — moves behind one internal session.",
                    "DataGrid 的提供器请求生命周期——排队、取代、失败保留、页码校正与取消——收进单一的内部会话。"),
                new DemoLocalizedText(
                    "Every Demo Catalog page now reads its visitor-facing copy from the bilingual text catalog, so a Chinese visitor is no longer greeted in English past the landing page.",
                    "Demo 目录的每个页面现在都从双语文案目录读取访客可见文案，中文访客离开首页后不会再看到英文界面。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Public API", "公共 API"),
                    [
                        new DemoLocalizedText(
                            "CloseFromBrowserAsync on BzsSelect, BzsMultiSelect, and BzsDateInput gains an optional restoreFocus argument, matching the surfaces already on the overlay seam.",
                            "BzsSelect、BzsMultiSelect 与 BzsDateInput 的 CloseFromBrowserAsync 新增可选的 restoreFocus 参数，与已接入浮层缝的表面保持一致。"),
                        new DemoLocalizedText(
                            "Rendered markup gains additive data-bzs-* contract attributes; no class, ARIA attribute, or element structure changed, so existing CSS keeps working.",
                            "渲染标记新增可叠加的 data-bzs-* 契约属性；类名、ARIA 属性与元素结构均未变化，既有 CSS 继续有效。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Tests and demo", "测试与 Demo"),
                    [
                        new DemoLocalizedText(
                            "Browser tests name a destination and a culture and let the catalog's link seam supply the address, instead of hand-building about eighty URLs from route strings.",
                            "浏览器测试改为指明目的地与语言，由目录的链接缝提供地址，不再用路由字符串手工拼接约八十个 URL。"),
                        new DemoLocalizedText(
                            "Two visual baselines capture an open anchored surface for the first time, so a panel that merely looks wrong is now caught by a gate.",
                            "两个视觉基线首次捕获处于展开状态的锚定表面，面板仅仅是看起来不对也会被门禁拦下。"),
                        new DemoLocalizedText(
                            "The showcase frame every demonstration repeats becomes one component instead of being written out about thirty times across ten pages.",
                            "每个演示重复的展示框架收敛为一个组件，不再在十个页面里书写约三十次。"),
                    ]),
            ],
            new DemoLocalizedText(
                "Source-compatible for every consumer. The three CloseFromBrowserAsync overloads gain an optional parameter, which is binary-breaking only for a caller compiled against 0.5.0 that is not recompiled; theme tokens, override hooks, parameters, events, and supported render modes are unchanged.",
                "对所有使用方源码兼容。三个 CloseFromBrowserAsync 重载新增可选参数，仅对以 0.5.0 编译且未重新编译的调用方构成二进制破坏；主题令牌、覆盖钩子、参数、事件与支持的渲染模式均未变化。")),
        new(
            "v0.5.0",
            "0.5.0",
            new DateTimeOffset(2026, 8, 24, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Feature release", "功能版本"),
            new DemoLocalizedText(
                "One semantic surface system",
                "统一的语义化表面系统"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.5.0 routes every component background, shadow, border, and scrim through semantic tokens: floating overlays share one surface, shadow, and radius set, modal scrims gain a per-scheme --bzs-scrim exposed as BzsThemeColors.Scrim, and the Demo Catalog now aliases library tokens instead of maintaining parallel palettes.",
                "Bzs.Blazor 0.5.0 将所有组件的背景、阴影、边框和遮罩统一接入语义令牌：浮层共享同一套表面、阴影与圆角令牌，模态遮罩获得按配色方案定义的 --bzs-scrim 并以 BzsThemeColors.Scrim 暴露，Demo 目录也不再维护平行调色板，而是别名引用库令牌。"),
            [
                new DemoLocalizedText(
                    "Every component surface resolves through --bzs-* tokens, so one theme change still moves the whole library; literal values survive only where the shape is the point.",
                    "所有组件表面均经 --bzs-* 令牌解析，一次主题变更即可移动整个库；只有形状本身即语义的地方保留字面值。"),
                new DemoLocalizedText(
                    "Dialogs, drawers, menus, popovers, tooltips, selects, autocomplete, and the date picker panel share --bzs-surface-overlay, --bzs-shadow-overlay, and --bzs-radius-overlay.",
                    "对话框、抽屉、菜单、弹出层、工具提示、选择器、自动完成与日期选择面板共享 --bzs-surface-overlay、--bzs-shadow-overlay 和 --bzs-radius-overlay。"),
                new DemoLocalizedText(
                    "Modal scrims use a per-scheme --bzs-scrim token backed by the strongly typed BzsThemeColors.Scrim, so dark mode stops reusing a light-mode wash.",
                    "模态遮罩使用按配色方案定义的 --bzs-scrim 令牌，并由强类型的 BzsThemeColors.Scrim 提供支持，深色模式不再复用浅色遮罩。"),
                new DemoLocalizedText(
                    "Dense list rows and calendar day cells tint with --bzs-surface-inset on hover and reserve depth for the pressed state, per the flat-lists rule.",
                    "按扁平列表规则，密集列表行与日历日期格悬停时以 --bzs-surface-inset 着色，并将立体感保留给按下状态。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Theme and public API", "主题与公共 API"),
                    [
                        new DemoLocalizedText(
                            "BzsThemeColors gains a positional Scrim member, which is a breaking constructor and Deconstruct change accepted before 1.0 in favor of a token that custom themes can actually control.",
                            "BzsThemeColors 新增按位置的 Scrim 成员，这是一次在 1.0 之前被接受的构造函数与 Deconstruct 破坏性变更，以换取自定义主题真正可控的令牌。"),
                        new DemoLocalizedText(
                            "Consumer override hooks such as --bzs-app-bar-shadow and the navigation drawer background keep their names but now fall back to semantic tokens.",
                            "--bzs-app-bar-shadow 等使用方覆盖钩子与导航抽屉背景保留原名称，但会回退到语义令牌。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Demo alignment", "Demo 对齐"),
                    [
                        new DemoLocalizedText(
                            "The Demo's --demo-* and --layout-* surface, text, border, status, shadow, and radius tokens alias the library tokens, and its two divergent purples collapse into one brand accent.",
                            "Demo 的 --demo-* 与 --layout-* 表面、文本、边框、状态、阴影和圆角令牌改为别名引用库令牌，两种分叉的紫色合并为一个品牌强调色。"),
                        new DemoLocalizedText(
                            "The Demo only still owns the brand accent, the status -text variants without library counterparts, and non-colour geometry; --bzs-primary and --bzs-focus-ring continue to demonstrate consumer overrides.",
                            "Demo 仅保留品牌强调色、库中没有对应物的状态 -text 变体以及非颜色几何值；--bzs-primary 与 --bzs-focus-ring 继续演示使用方覆盖。"),
                    ]),
            ],
            new DemoLocalizedText(
                "BzsThemeColors.Scrim is a breaking positional constructor and Deconstruct change for custom themes; all other surface work is token-level and keeps existing override hook names.",
                "对自定义主题而言，BzsThemeColors.Scrim 是一次按位置传参的构造函数与 Deconstruct 破坏性变更；其余表面工作均发生在令牌层面，并保留既有覆盖钩子名称。")),
        new(
            "v0.4.1",
            "0.4.1",
            new DateTimeOffset(2026, 8, 23, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Patch release", "补丁版本"),
            new DemoLocalizedText(
                "A mature DataGrid: querying, columns, and presentation",
                "成熟的 DataGrid：查询、列与呈现"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.4.1 completes the DataGrid core expected of an established grid library: client-side filtering with global search, multi-column sorting, richer column control, resizable and sticky columns, row details, and footer aggregates, all remaining controlled and bilingual.",
                "Bzs.Blazor 0.4.1 补齐 DataGrid 作为成熟表格库的核心能力：客户端筛选与全局搜索、多列排序、更完整的列控制、可调整与冻结列、行详情与页脚聚合，全部保持受控与双语。"),
            [
                new DemoLocalizedText(
                    "Items mode gains client-side filtering and global search, plus NotContains, IsEmpty, IsNotEmpty text operators and multi-value Choice filters.",
                    "Items 模式获得客户端筛选与全局搜索，新增不包含、为空、不为空文本运算符与多值 Choice 筛选。"),
                new DemoLocalizedText(
                    "Multi-column sorting with precedence badges, per-column Align, Width, MinWidth, Sticky, Visible, Hideable, and Resizable options, and a toolbar column chooser.",
                    "多列排序带优先级序号，列级 Align、Width、MinWidth、Sticky、Visible、Hideable、Resizable 选项，以及工具栏列选择器。"),
                new DemoLocalizedText(
                    "Density, striped, bordered, and sticky-header presentation with expandable row details, row activation, and footer aggregates that summarize every queried row.",
                    "密度、斑马纹、边框与粘性表头呈现，配合可展开行详情、行激活，以及汇总全部查询行的页脚聚合。"),
                new DemoLocalizedText(
                    "Fixes the undefined --bzs-primary-contrast token, keeps column resizing CSP-safe through the CSSOM, clamps pages narrowed by client filters, and passes the axe gate for resize separators.",
                    "修复未定义的 --bzs-primary-contrast 令牌，列宽调整经 CSSOM 保持 CSP 安全，客户端筛选收窄时夹取页码，并修复调整手柄的 axe 违规。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Querying", "查询"),
                    [
                        new DemoLocalizedText(
                            "ClientFiltering applies typed filters and SearchText to Items before sorting and paging; provider requests now carry Sorts and SearchText alongside Sort.",
                            "ClientFiltering 在排序与分页前将类型化筛选与 SearchText 应用于 Items；提供器请求现在随 Sort 一并携带 Sorts 与 SearchText。"),
                        new DemoLocalizedText(
                            "Multi-sort cycles per column from the header, accumulates precedence through the column menu, and keeps the single-sort contract unchanged.",
                            "多列排序可从表头逐列循环，经列菜单累积优先级，单列排序契约保持不变。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Columns and interaction", "列与交互"),
                    [
                        new DemoLocalizedText(
                            "Pointer and keyboard column resizing report committed widths through ColumnResized while widths live on col elements through the CSSOM.",
                            "指针与键盘调整列宽经 ColumnResized 上报最终宽度，宽度本身通过 CSSOM 写在 col 元素上。"),
                        new DemoLocalizedText(
                            "Detail rows expand through controlled ExpandedItemKeys and rows activate through RowClick with keyboard support.",
                            "行详情经受控 ExpandedItemKeys 展开，行激活经 RowClick 触发并支持键盘。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Delivery", "交付"),
                    [
                        new DemoLocalizedText(
                            "Static SSR keeps emitting useful inert markup without inline styles; the package budgets grow to fit the larger assembly.",
                            "静态 SSR 继续输出有用的惰性标记且不产生内联样式；包体积预算随程序集增大而上调。"),
                    ]),
            ],
            new DemoLocalizedText(
                "No breaking changes to previously shipped public APIs.",
                "对已发布的公共 API 没有破坏性变更。")),
        new(
            "v0.4.0",
            "0.4.0",
            new DateTimeOffset(2026, 8, 20, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Feature release", "功能版本"),
            new DemoLocalizedText(
                "Productivity workflows, resizable navigation, and identity",
                "生产力工作流、可调整导航与身份展示"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.4.0 expands DataGrid productivity workflows, adds resizable navigation drawers and composable avatar identities, and centralizes Demo Catalog destinations across hosts.",
                "Bzs.Blazor 0.4.0 扩展 DataGrid 生产力工作流，新增可调整大小的导航抽屉与可组合头像身份，并在各宿主间统一 Demo Catalog 目的地。"),
            [
                new DemoLocalizedText(
                    "DataGrid adds toolbar composition, result and filter summaries, richer filtering, and explicit workflow controls.",
                    "DataGrid 新增工具栏组合、结果与筛选摘要、更丰富的筛选以及显式工作流控制。"),
                new DemoLocalizedText(
                    "NavigationDrawer supports pointer and keyboard resizing while preserving responsive shell alignment.",
                    "NavigationDrawer 支持指针与键盘调整大小，同时保持响应式应用壳对齐。"),
                new DemoLocalizedText(
                    "Avatar identities support visible names and optional trailing actions without hard-coded account semantics.",
                    "Avatar 身份支持可见名称和可选尾部操作，不硬编码账户语义。"),
                new DemoLocalizedText(
                    "Demo Catalog destinations now share host-aware routes, localized presentation, culture, and base-path behavior.",
                    "Demo Catalog 目的地现在共享宿主感知路由、本地化 presentation、文化参数和 base-path 行为。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Productivity and navigation", "生产力与导航"),
                    [
                        new DemoLocalizedText(
                            "Provider-backed DataGrid workflows retain accepted rows, retry semantics, controlled state, and accessible commands.",
                            "基于 provider 的 DataGrid 工作流保留已接受行、重试语义、受控状态和可访问命令。"),
                        new DemoLocalizedText(
                            "Resizable drawers synchronize preferred width with the application shell and constrain it as containers change.",
                            "可调整抽屉会将首选宽度与应用壳同步，并在容器变化时约束有效宽度。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Identity and Demo delivery", "身份与 Demo 交付"),
                    [
                        new DemoLocalizedText(
                            "Avatar composition keeps image, fallback, visible identity, accessibility, and optional actions coherent.",
                            "Avatar 组合统一处理图片、fallback、可见身份、可访问性和可选操作。"),
                        new DemoLocalizedText(
                            "Full and standalone Demo hosts consume the same capability-filtered destination and runtime presentation.",
                            "完整与独立 Demo 宿主使用同一套按能力过滤的目的地与运行时 presentation。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Compatibility", "兼容性"),
                    [
                        new DemoLocalizedText(
                            "Existing URLs and render modes remain supported; the new public contracts are additive.",
                            "现有 URL 和渲染模式继续受支持；新增公共契约均为增量扩展。"),
                    ]),
            ],
            new DemoLocalizedText(
                "No breaking changes to previously published APIs or supported render modes.",
                "对已发布 API 和支持的渲染模式没有破坏性变更。")),
        new(
            "v0.3.0",
            "0.3.0",
            new DateTimeOffset(2026, 8, 17, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Feature release", "功能版本"),
            new DemoLocalizedText(
                "Forms, data workflows, and navigation drawers",
                "表单、数据工作流与导航抽屉"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.3.0 expands text and password input behavior, adds explicit DataGrid refresh and selection controls, and completes the modal navigation-drawer lifecycle across supported render modes.",
                "Bzs.Blazor 0.3.0 扩展文本与密码输入行为，新增显式 DataGrid 刷新和选择控制，并在所有受支持的渲染模式中完善模态导航抽屉生命周期。"),
            [
                new DemoLocalizedText(
                    "TextInput supports semantic input types and configurable change or input update timing.",
                    "TextInput 支持语义化输入类型，以及可配置的 change 或 input 更新时机。"),
                new DemoLocalizedText(
                    "PasswordInput adds an accessible, optional reveal control without changing EditForm integration.",
                    "PasswordInput 新增可访问且可选的明文显示控件，同时保持 EditForm 集成。"),
                new DemoLocalizedText(
                    "DataGrid can refresh providers explicitly, hide footer controls independently, and select the current page.",
                    "DataGrid 可显式刷新数据提供器、独立隐藏页脚控件，并选择当前页。"),
                new DemoLocalizedText(
                    "Modal navigation drawers now manage focus, Escape, background isolation, scroll locking, and responsive cleanup.",
                    "模态导航抽屉现在会管理焦点、Escape、背景隔离、滚动锁定和响应式清理。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Forms and data workflows", "表单与数据工作流"),
                    [
                        new DemoLocalizedText(
                            "TextInput exposes Text, Email, and Search types with Change and Input update modes.",
                            "TextInput 提供 Text、Email 和 Search 类型，以及 Change 和 Input 更新模式。"),
                        new DemoLocalizedText(
                            "PasswordInput supports localized reveal and conceal labels while preserving controlled value flow.",
                            "PasswordInput 支持本地化的显示与隐藏标签，同时保留受控值流。"),
                        new DemoLocalizedText(
                            "DataGrid RefreshAsync, footer visibility options, and current-page select-all work with in-memory and provider-backed data.",
                            "DataGrid 的 RefreshAsync、页脚可见性选项和当前页全选同时适用于内存数据与提供器数据。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Navigation and delivery", "导航与交付"),
                    [
                        new DemoLocalizedText(
                            "Modal drawers coordinate focus restoration, background inertness, scroll locking, and viewport changes without leaking browser state.",
                            "模态抽屉会协调焦点恢复、背景 inert 状态、滚动锁定和视口变化，且不会泄漏浏览器状态。"),
                        new DemoLocalizedText(
                            "Package consumers verify the new capabilities in Server, WebAssembly, Auto, trimming, and WebAssembly AOT paths.",
                            "包使用方测试会在 Server、WebAssembly、Auto、裁剪和 WebAssembly AOT 路径中验证这些新能力。"),
                    ]),
            ],
            new DemoLocalizedText(
                "No breaking changes to previously published APIs; this feature release adds public components, options, and methods.",
                "对既有已发布 API 没有破坏性变更；本功能版本新增了公共组件、选项和方法。")),
        new(
            "v0.2.3",
            "0.2.3",
            new DateTimeOffset(2026, 8, 17, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Patch release", "补丁版本"),
            new DemoLocalizedText(
                "Bilingual Demo and shared landing page",
                "双语 Demo 与共享首页"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.2.3 improves Demo discovery with Chinese-first bilingual navigation, persistent theming, and a shared release-aware landing page while preserving the runtime API surface.",
                "Bzs.Blazor 0.2.3 通过中文优先的双语导航、持久化主题和共享版本首页改善 Demo 探索体验，同时保持运行时 API 不变。"),
            [
                new DemoLocalizedText(
                    "A Chinese-first catalog shell keeps the selected culture across Demo navigation.",
                    "中文优先的目录外壳会在 Demo 导航期间保留所选语言。"),
                new DemoLocalizedText(
                    "Light, dark, and system theme choices persist across the Demo hosts.",
                    "浅色、深色和跟随系统主题会在各 Demo 宿主间持久保存。"),
                new DemoLocalizedText(
                    "A shared responsive landing page presents installation, component previews, and release details.",
                    "共享响应式首页集中展示安装方式、组件预览和版本详情。"),
                new DemoLocalizedText(
                    "The static language fallback now matches the interactive segmented control before interactivity is ready.",
                    "静态语言 fallback 在交互就绪前也与分段选择控件保持一致。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Demo experience", "Demo 体验"),
                    [
                        new DemoLocalizedText(
                            "The catalog shell, navigation, release surfaces, and landing content are shared across hosted and standalone Demo modes.",
                            "目录外壳、导航、版本界面和首页内容在托管与独立 Demo 模式间共享。"),
                        new DemoLocalizedText(
                            "Logo and favicon assets provide a consistent Bzs.Blazor identity across the Demo.",
                            "Logo 与 favicon 资源为整个 Demo 提供一致的 Bzs.Blazor 品牌识别。"),
                        new DemoLocalizedText(
                            "Theme selection is persisted while consumer applications remain responsible for their own theme policy.",
                            "Demo 会持久保存主题选择，而使用方应用仍负责自身的主题策略。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Reliability and delivery", "可靠性与交付"),
                    [
                        new DemoLocalizedText(
                            "Static SSR language links retain segmented styling with hover, focus, forced-colors, and reduced-motion behavior.",
                            "静态 SSR 语言链接保留分段样式，并覆盖悬停、焦点、强制颜色和减少动画模式。"),
                        new DemoLocalizedText(
                            "Browser coverage verifies the language fallback with JavaScript disabled.",
                            "浏览器测试会在禁用 JavaScript 时验证语言 fallback。"),
                        new DemoLocalizedText(
                            "DatePicker keyboard coverage now reflects standards-aligned month-end clamping.",
                            "DatePicker 键盘测试现在正确反映符合标准的月末截断行为。"),
                    ]),
            ],
            new DemoLocalizedText(
                "No breaking changes and no new runtime APIs; this release focuses on the Demo and release experience.",
                "没有破坏性变更，也没有新增运行时 API；本次发布聚焦 Demo 与版本体验。")),
        new(
            "v0.2.2",
            "0.2.2",
            new DateTimeOffset(2026, 8, 15, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Patch release", "补丁版本"),
            new DemoLocalizedText(
                "Anchored overlay lifecycle hardening",
                "锚定浮层生命周期加固"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.2.2 consolidates anchored overlay state behind a shared session and fixes concurrency, focus restoration, retry, and disposal behavior.",
                "Bzs.Blazor 0.2.2 通过共享会话统一锚定浮层状态，并修复并发、焦点恢复、重试和释放行为。"),
            [
                new DemoLocalizedText(
                    "Popover, Tooltip, Menu, ContextMenu, and Autocomplete share one internal overlay lifecycle.",
                    "Popover、Tooltip、Menu、ContextMenu 和 Autocomplete 共享同一套内部浮层生命周期。"),
                new DemoLocalizedText(
                    "Concurrent close requests coalesce into one controlled transition.",
                    "并发关闭请求会合并为一次受控状态转换。"),
                new DemoLocalizedText(
                    "Focus restoration survives controlled renders and transient JavaScript retries.",
                    "焦点恢复可跨越受控重渲染和瞬时 JavaScript 重试。"),
                new DemoLocalizedText(
                    "Disposal and rejected context-menu invocations no longer leak stale overlay state.",
                    "释放流程和被拒绝的上下文菜单调用不再遗留过期浮层状态。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Concurrency and focus", "并发与焦点"),
                    [
                        new DemoLocalizedText(
                            "Latest-state-wins synchronization serializes initialization, retries, and close callbacks.",
                            "最新状态优先的同步机制会串行处理初始化、重试和关闭回调。"),
                        new DemoLocalizedText(
                            "Accepted closes preserve focus intent even when a controlled parent replays an intermediate open render.",
                            "即使受控父组件重放中间打开状态，已接受的关闭操作仍会保留焦点意图。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Compatibility", "兼容性"),
                    [
                        new DemoLocalizedText(
                            "Razor markup, CSS, JavaScript module paths, export names, and public APIs remain unchanged.",
                            "Razor 标记、CSS、JavaScript 模块路径、导出名称和公共 API 均保持不变。"),
                    ]),
            ],
            new DemoLocalizedText(
                "No breaking changes to previously published APIs or supported render modes.",
                "对已发布 API 和支持的渲染模式没有破坏性变更。")),
        new(
            "v0.2.1",
            "0.2.1",
            new DateTimeOffset(2026, 8, 9, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Patch release", "补丁版本"),
            new DemoLocalizedText(
                "Release announcement and UI hardening",
                "版本公告与 UI 稳定性"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.2.1 finalizes the productivity component wave with accessibility, keyboard interaction, and Demo release experience fixes.",
                "Bzs.Blazor 0.2.1 通过可访问性、键盘交互和 Demo 版本公告修复，完成生产力控件系列的发布收尾。"),
            [
                new DemoLocalizedText(
                    "Localized Breadcrumb defaults and culture-aware Badge counts.",
                    "本地化 Breadcrumb 默认名称，并按当前文化格式化 Badge 数字。"),
                new DemoLocalizedText(
                    "Menu keyboard navigation no longer scrolls the content region, which is now keyboard focusable by default.",
                    "Menu 键盘导航不再滚动内容区，主内容区也默认支持键盘聚焦。"),
                new DemoLocalizedText(
                    "A localized What's new entry now provides a latest-release badge, tooltip, dialog, and complete release archive.",
                    "新增本地化更新公告入口，提供最新版徽标、工具提示、弹窗和完整版本归档。"),
                new DemoLocalizedText(
                    "Announcement persistence and JavaScript module cleanup now degrade safely when browser APIs are unavailable.",
                    "浏览器 API 不可用时，公告持久化和 JavaScript 模块清理现在会安全降级。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("Fixes and accessibility", "修复与可访问性"),
                    [
                        new DemoLocalizedText(
                            "Breadcrumb landmarks use localized defaults while preserving explicit consumer labels.",
                            "Breadcrumb 地标使用本地化默认名称，同时保留使用方显式标签。"),
                        new DemoLocalizedText(
                            "Arrow, Home, and End navigation in Menu prevents browser scrolling while retaining predictable focus movement.",
                            "Menu 的方向键、Home 和 End 导航会阻止浏览器滚动，并保持可预测的焦点移动。"),
                        new DemoLocalizedText(
                            "Badge counts use the active culture, and scrollable main content is keyboard reachable with an overridable tabindex.",
                            "Badge 数字使用当前文化，且可滚动主内容支持键盘访问并允许覆盖 tabindex。"),
                        new DemoLocalizedText(
                            "Unused overlay trigger references were removed without changing public component contracts.",
                            "移除未使用的浮层触发器引用，不改变公共组件契约。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Release experience", "发布体验"),
                    [
                        new DemoLocalizedText(
                            "The unread badge tracks only the latest announcement and acknowledgement stores only that release identifier.",
                            "未读徽标仅跟踪最新公告，确认时也只保存该版本标识。"),
                        new DemoLocalizedText(
                            "The release archive presents highlights, categorized details, deferred scope, and compatibility notes in English and Simplified Chinese.",
                            "版本归档以英文和简体中文展示主要更新、分类详情、延期范围和兼容性说明。"),
                        new DemoLocalizedText(
                            "Storage failures fall back to session acknowledgement, and failed module imports no longer rethrow during disposal.",
                            "存储失败时降级为会话内已读，模块导入失败也不会在释放时再次抛出。"),
                    ]),
            ],
            new DemoLocalizedText(
                "No breaking changes to the public contracts introduced by the 0.2.0 release candidate.",
                "对 0.2.0 候选版本引入的公共契约没有破坏性变更。")),
        new(
            "v0.2.0",
            "0.2.0",
            new DateTimeOffset(2026, 8, 9, 0, 0, 0, TimeSpan.Zero),
            new DemoLocalizedText("Release candidate", "候选版本"),
            new DemoLocalizedText(
                "The productivity component wave",
                "生产力控件系列"),
            new DemoLocalizedText(
                "Bzs.Blazor 0.2.0 adds the interaction and data primitives needed for compact, data-heavy application workflows.",
                "Bzs.Blazor 0.2.0 加入面向紧凑型数据应用工作流的交互与数据基础控件。"),
            [
                new DemoLocalizedText(
                    "Popover, tooltip, menu, context menu, navigation, breadcrumbs, and pagination.",
                    "新增弹出层、工具提示、菜单、上下文菜单、导航、面包屑和分页。"),
                new DemoLocalizedText(
                    "Badges, chips, avatars, and skeletons for dense status surfaces.",
                    "新增适用于高密度状态界面的徽标、标签、头像和骨架屏。"),
                new DemoLocalizedText(
                    "Provider-backed autocomplete and controlled file selection with EditForm integration.",
                    "新增支持数据提供器的自动完成，以及集成 EditForm 的受控文件选择。"),
                new DemoLocalizedText(
                    "A typed DataGrid with sorting, filtering, paging, selection, templates, and asynchronous providers.",
                    "新增类型化 DataGrid，支持排序、筛选、分页、选择、模板和异步数据提供器。"),
                new DemoLocalizedText(
                    "The same productivity workbench now runs across Static SSR, Server, WebAssembly, Auto, and standalone WebAssembly.",
                    "同一套生产力工作台现已覆盖静态 SSR、Server、WebAssembly、Auto 和独立 WebAssembly。"),
            ],
            [
                new DemoReleaseSection(
                    new DemoLocalizedText("New public contracts", "新增公共契约"),
                    [
                        new DemoLocalizedText(
                            "Anchored interaction: Popover, Tooltip, Menu, MenuItem, and ContextMenu with logical placement and controlled dismissal.",
                            "锚定交互：Popover、Tooltip、Menu、MenuItem 和 ContextMenu，支持逻辑定位与受控关闭。"),
                        new DemoLocalizedText(
                            "Navigation and status: NavMenu, NavItem, Breadcrumbs, Pagination, Skeleton, Badge, Chip, and Avatar.",
                            "导航与状态：NavMenu、NavItem、Breadcrumbs、Pagination、Skeleton、Badge、Chip 和 Avatar。"),
                        new DemoLocalizedText(
                            "Asynchronous input: provider-backed Autocomplete and EditForm-integrated FileUpload.",
                            "异步输入：基于数据提供器的 Autocomplete 与集成 EditForm 的 FileUpload。"),
                        new DemoLocalizedText(
                            "Tabular data: typed DataGrid columns, providers, requests, results, sorting, selection, and filter contracts.",
                            "表格数据：类型化 DataGrid 列、数据提供器、请求、结果、排序、选择和筛选契约。"),
                        new DemoLocalizedText(
                            "All new runtime strings ship in English and Simplified Chinese without adding a third-party UI dependency.",
                            "所有新增运行时文案均提供英文和简体中文，且没有增加第三方 UI 依赖。"),
                    ]),
                new DemoReleaseSection(
                    new DemoLocalizedText("Deliberately deferred", "明确延期范围"),
                    [
                        new DemoLocalizedText(
                            "DataGrid editing, grouping, hierarchy, drag-and-drop, frozen columns, virtualization, export, and persisted preferences.",
                            "DataGrid 编辑、分组、层级、拖放、冻结列、虚拟化、导出和持久化偏好。"),
                        new DemoLocalizedText(
                            "Nested submenus and Autocomplete free-text values; upload transport, storage, security scanning, retry, and resume remain consumer-owned.",
                            "嵌套子菜单和 Autocomplete 自由文本；上传传输、存储、安全扫描、重试与续传仍由使用方负责。"),
                        new DemoLocalizedText(
                            "TreeView, Accordion, Stepper, advanced pickers, Slider, Rating, Splitter, Timeline, and DropZone.",
                            "TreeView、Accordion、Stepper、高级选择器、Slider、Rating、Splitter、Timeline 和 DropZone。"),
                        new DemoLocalizedText(
                            "Charts, Scheduler, Gantt, Spreadsheet, rich text, maps, media, AI/chat, and a public generic portal adapter.",
                            "Charts、Scheduler、Gantt、Spreadsheet、富文本、地图、媒体、AI/聊天以及公共通用 portal 适配器。"),
                    ]),
            ],
            new DemoLocalizedText(
                "No breaking changes to previously shipped public APIs.",
                "对已发布的公共 API 没有破坏性变更。")),
    ];

    public static DemoReleaseEntry Latest => All[0];
}
