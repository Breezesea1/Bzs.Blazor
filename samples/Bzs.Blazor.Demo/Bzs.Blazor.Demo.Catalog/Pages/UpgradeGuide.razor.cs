using System.Globalization;

namespace Bzs.Blazor.Demo.Client.Pages;

public partial class UpgradeGuide
{
    private bool _preview;

    private static string T(string chinese, string english) =>
        DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name) ? chinese : english;

    private sealed record Replacement(string Previous, string Chinese, string English);

    private static readonly Replacement[] Rules =
    [
        new("BzsButtonSize · BzsAvatarSize · BzsSkeletonSize",
            "三个枚举的 0、1、2 都依次对应 BzsSize.Small、Medium、Large。新增的 ExtraSmall 和 ExtraLarge 由用户另选，各控件按用途决定实际尺寸。",
            "For each old enum, map 0, 1 and 2 to BzsSize.Small, Medium and Large. ExtraSmall and ExtraLarge are new choices. Dimensions depend on the control."),
        new("BzsButtonVariant.Danger",
            "把旧值 4 转为 Color = BzsColor.Error。保留 Primary、Secondary、Outline 或 Ghost 表达外观，描边危险操作使用 Outline。",
            "Map the old value 4 to Color = BzsColor.Error. Keep Primary, Secondary, Outline or Ghost as the treatment. Use Outline for a destructive outlined action."),
        new("BzsMessageSeverity · BzsToastSeverity",
            "BzsBadge、BzsMessage、BzsToastOptions 和 BzsToastSnapshot 改用 BzsSeverity。按原名映射 Information、Success、Warning、Error（旧值 0 至 3）。",
            "BzsBadge, BzsMessage, BzsToastOptions and BzsToastSnapshot take BzsSeverity. Map 0 through 3 by name to Information, Success, Warning and Error."),
        new("BzsDataGridDensity",
            "旧值 0 和 1 分别改为 BzsDensity.Compact 和 Comfortable。Auto 随主指针变化。需要固定行高时请明确设置密度。",
            "Map 0 and 1 to BzsDensity.Compact and Comfortable. Auto follows the primary pointer. Set an explicit density for consistent row sizing."),
        new("BzsSurfaceLevel.Base · Overlay",
            "Base 改为 Flat，Raised 和 Inset 保持原名。旧值 3 表示 Overlay，普通浮层改用 Floating，对话框和抽屉用 Modal。新值 3 表示 Elevated。",
            "Replace Base with Flat. Keep Raised and Inset. Old value 3 meant Overlay. Use Floating for popups and Modal for dialogs and drawers. Value 3 now means Elevated."),
        new("BzsThemeShape · BzsThemeDepth",
            "从 BzsThemes.Default 开始，使用 with 单独修改。把 OverlayRadius 拆为 FloatingRadius 和 ModalRadius，另外设置 SmallRadius。把 OverlayShadow 拆为 ElevatedShadow、FloatingShadow 和 ModalShadow。",
            "Start from BzsThemes.Default and use with for individual changes. Split OverlayRadius into FloatingRadius and ModalRadius, adding SmallRadius. Split OverlayShadow into ElevatedShadow, FloatingShadow and ModalShadow."),
        new("BzsThemeColors · BzsThemeTypography",
            "更新构造和解构。保留 Scrim。新增四组 BzsStatusColors，分别为 SuccessColors、WarningColors、ErrorColors 和 InfoColors，每组定义文字、填充、边缘和悬停颜色。字体补充 FontWeightSemibold。局部覆盖用 BzsThemeScope。运行时自定义样式需使用响应的 CspNonce。",
            "Update constructors and deconstruction. Keep Scrim. Add four BzsStatusColors sets (SuccessColors, WarningColors, ErrorColors and InfoColors) with text, fill, edge and hover values. Include FontWeightSemibold. Use BzsThemeScope locally and supply the response CspNonce for runtime styles."),
    ];

    private static readonly Replacement[] GridRules =
    [
        new("Page · PageSize · Sort · Sorts · Filters · SearchText · ClientFiltering",
            "使用 BzsGridQuery 和 QueryChanged 替换这些参数及对应回调。页码从 1 开始，单列排序也放入 Sorts。两种旧排序冲突时先由应用裁决。本地 Items 自动应用查询，远端 Provider 接收 BzsDataGridRequest，新增可选的 filterGroup 和 window。",
            "Replace these parameters and their change callbacks with BzsGridQuery and QueryChanged. Pages start at one. Put even a single sort in Sorts and resolve conflicting old sorts first. Local Items apply the query. A remote Provider receives BzsDataGridRequest with optional filterGroup and window."),
        new("SelectionMode · SelectedItem · SelectedItems",
            "使用 BzsGridSelection<TItem> 和 SelectionChanged。Mode 保存选择方式，Items 保存选中记录。取消单选时使用空列表。按稳定 ItemKey 恢复有权访问的记录。",
            "Use BzsGridSelection<TItem> and SelectionChanged. Store the mode in Mode and the records in Items. Use an empty list to clear single selection. Resolve permitted records by stable ItemKey."),
        new("HiddenColumnKeys · HiddenColumnKeysChanged · ColumnResized · BzsDataGridColumnResizeEventArgs",
            "用 BzsGridLayout 和 LayoutChanged 统一处理列顺序和覆盖值。按列键设置 BzsGridColumnLayout 的 Visible、Width 和 Sticky。省略的值继承列声明。",
            "Use BzsGridLayout and LayoutChanged for order and overrides. Set Visible, Width and Sticky by key on BzsGridColumnLayout. Omitted values inherit the column declaration."),
    ];

    private static string ActionExample => $$"""
        <BzsButton Variant="BzsButtonVariant.Outline" Color="BzsColor.Error"
                   Size="BzsSize.Small" Click="() => preview = !preview">{{T("预览归档操作", "Preview archive")}}</BzsButton>
        @if (preview)
        {
            <BzsMessage Severity="BzsSeverity.Warning">{{T("仅预览，记录保持原样。", "Preview only. All records are unchanged.")}}</BzsMessage>
        }
        @code { private bool preview; }
        """;

    private const string GridExample = """
        <BzsDataGrid TItem="Row" Items="rows" ItemKey="row => row.Id" @bind-Query="query"
                     @bind-Selection="selection" Layout="layout" LayoutChanged="Apply"
                     ShowColumnChooser="true" ResizableColumns="true">
            <BzsDataGridColumn TItem="Row" Key="name" Title="Name" ValueSelector="row => row.Name" />
            <BzsDataGridColumn TItem="Row" Key="lead" Title="Lead" ValueSelector="row => row.Lead" />
        </BzsDataGrid>
        @code {
            private sealed record Row(int Id, string Name, string Lead);
            private readonly Row[] rows = [new(1, "Inlet", "Noah"), new(2, "Harbor", "Chen")];
            private BzsGridQuery query = new(pageSize: 1);
            private BzsGridSelection<Row> selection = new(BzsDataGridSelectionMode.Multiple);
            private BzsGridLayout layout = new();
            private void Apply(BzsGridLayout proposed)
            {
                if (!proposed.Columns.Any(c => c.ColumnKey == "name" && c.Visible is false))
                    layout = proposed;
            }
        }
        """;

    private const string Saved = """
        {"version":"0.7.0","columns":[{"key":"owner","width":160},
          {"key":"retired","hidden":true},{"key":"name","width":210}]}
        """;
}
