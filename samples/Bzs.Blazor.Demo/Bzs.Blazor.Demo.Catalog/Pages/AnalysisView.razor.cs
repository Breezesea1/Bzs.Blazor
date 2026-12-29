using System.Globalization;
using System.Text.Json;
using Bzs.Blazor.Demo.Client.Components;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Demo.Client.Pages;

public sealed partial class AnalysisView
{
    private const decimal ExampleMinimumAmount = 40m;
    private static readonly int[] PageSizes = [2, 4];
    private static readonly BzsDataGridSort[] ExampleSorts =
    [
        new("amount", BzsDataGridSortDirection.Descending),
        new("id", BzsDataGridSortDirection.Ascending),
    ];
    private static readonly SavedView Example = new(
        BzsGridViewSerializer.SerializeQuery(new(page: 2, pageSize: 2, sorts: ExampleSorts,
            filterGroup: CreateFilters(ExampleMinimumAmount))),
        BzsGridViewSerializer.SerializeLayout(new(
            [new("amount", width: 156), new("note", visible: false)], ["id", "amount", "item", "note"])));

    private BzsGridQuery _query = new(pageSize: 2);
    private BzsGridLayout _layout = new();
    private BzsGridSelection<GridFlowRow> _selection = new(BzsDataGridSelectionMode.Multiple);
    private GridFlowRow[] _rows = [];
    private GridFlowProvider _provider = default!;
    private decimal _minimumAmountDraft = ExampleMinimumAmount;
    private SavedView _addressView;
    private bool _restoreFailed;
    private bool _saved;

    [SupplyParameterFromQuery(Name = "viewQuery")]
    private string? SavedQuery { get; set; }

    [SupplyParameterFromQuery(Name = "viewLayout")]
    private string? SavedLayout { get; set; }

    private string SelectionSummary => _selection.Items.Count == 0
        ? T("未选择记录", "No records selected")
        : T("ID ", "IDs ") + string.Join(", ", _selection.Items.Select(row => row.Id).Order());

    private string AdvancedConditionSummary => _query.FilterGroup switch
    {
        null => T("未启用。选择“应用条件”，即可按最低金额和备注筛选。",
            "Inactive. Apply the condition to filter by minimum amount and note."),
        {
            Join: BzsGridFilterJoin.Any,
            Conditions:
            [
                BzsGridFilterGroup
                {
                    Join: BzsGridFilterJoin.All,
                    Conditions:
                    [
                        BzsDataGridNumberFilter { ColumnKey: "amount", Operator: BzsDataGridComparisonOperator.GreaterThan } amount,
                        BzsDataGridTextFilter { ColumnKey: "item", Operator: BzsDataGridTextOperator.IsNotEmpty },
                    ],
                },
                BzsDataGridTextFilter { ColumnKey: "note", Operator: BzsDataGridTextOperator.IsEmpty },
            ],
        } => T($"已启用。匹配（金额大于 {amount.Value} 且物品有名称）或（备注为空字符串）的记录。",
            $"Active. Matches rows where (amount exceeds {amount.Value} and the item has a name) or (the note is an empty string)."),
        _ => T("已启用。此视图的条件见表格筛选摘要。",
            "Active. See the grid’s filter summary for this view’s conditions."),
    };

    protected override void OnInitialized()
    {
        _rows =
        [
            new(1, T("沿岸传感器", "Harbor sensor"), 1234.5m, T("待核查", "Inspect after delivery")),
            new(2, T("密封盒", "Sealed case"), 45m, "temperature, \"check\"\n夜班"),
            new(3, T("试验面板", "Test panel"), 120m, null),
            new(4, T("支架", "Bracket"), 15.5m, ""),
            new(5, T("电源装置", "Power supply"), 190.25m, T("优先", "Priority")),
            new(6, T("显示器", "Display"), null, "=1+1"),
            new(7, T("安装套件", "Mounting kit"), 56m, null),
        ];
        _provider = new(_rows);
    }

    protected override void OnParametersSet()
    {
        var addressView = new SavedView(SavedQuery, SavedLayout);
        if (addressView != _addressView)
        {
            _addressView = addressView;
            Restore(addressView);
        }
    }

    private void RestoreExample()
    {
        _saved = false;
        if (_addressView == Example)
        {
            Restore(Example);
        }
        else
        {
            OpenView(Example);
        }
    }

    private void SaveCurrentView()
    {
        var current = new SavedView(BzsGridViewSerializer.SerializeQuery(_query), BzsGridViewSerializer.SerializeLayout(_layout));
        _saved = true;
        if (current != _addressView)
        {
            OpenView(current);
        }
    }

    private void OpenView(SavedView view) => Navigation.NavigateTo(Navigation.GetUriWithQueryParameters(
        new Dictionary<string, object?> { ["viewQuery"] = view.Query, ["viewLayout"] = view.Layout }));

    private void Restore(SavedView view)
    {
        try
        {
            if (view is { Query: null, Layout: null })
            {
                _query = new(pageSize: 2);
                _layout = new();
            }
            else
            {
                if (view is not { Query: { } queryJson, Layout: { } layoutJson })
                {
                    throw new JsonException("The saved view requires both settings documents.");
                }

                var query = BzsGridViewSerializer.DeserializeQuery(queryJson);
                var layout = BzsGridViewSerializer.DeserializeLayout(layoutJson);
                if (!PageSizes.Contains(query.PageSize)
                    || query.Sorts.Any(sort => sort.ColumnKey is not ("id" or "item" or "amount"))
                    || !query.Filters.All(IsSupported)
                    || query.FilterGroup is not null && !IsSupported(query.FilterGroup)
                    || layout.Columns.Any(column => column is { ColumnKey: "id", Visible: false }))
                {
                    throw new JsonException("The saved view refers to unavailable grid settings.");
                }

                _query = query;
                _layout = layout;
            }

            _minimumAmountDraft = _query.FilterGroup?.Conditions.FirstOrDefault() is BzsGridFilterGroup
            {
                Conditions: [BzsDataGridNumberFilter { ColumnKey: "amount", Operator: BzsDataGridComparisonOperator.GreaterThan } amount, ..],
            } ? amount.Value : ExampleMinimumAmount;
            _restoreFailed = false;
        }
        catch (JsonException)
        {
            _restoreFailed = true;
        }
    }

    private static bool IsSupported(BzsGridFilterExpression expression) => expression switch
    {
        BzsGridFilterGroup group => group.Conditions.All(IsSupported),
        BzsDataGridNumberFilter { ColumnKey: "amount" } => true,
        BzsDataGridTextFilter { ColumnKey: "item" or "note" } => true,
        _ => false,
    };

    private void ApplyCondition()
    {
        _query = new(pageSize: _query.PageSize, searchText: _query.SearchText,
            filters: _query.Filters, sorts: _query.Sorts, filterGroup: CreateFilters(_minimumAmountDraft));
        MarkChanged();
    }

    private void MarkChanged() => _saved = false;

    private void ClearSelection() => _selection = new(BzsDataGridSelectionMode.Multiple);

    private static BzsGridFilterGroup CreateFilters(decimal minimumAmount) => new(BzsGridFilterJoin.Any,
    [
        new BzsGridFilterGroup(BzsGridFilterJoin.All,
        [
            new BzsDataGridNumberFilter("amount", minimumAmount, BzsDataGridComparisonOperator.GreaterThan),
            new BzsDataGridTextFilter("item", BzsDataGridTextOperator.IsNotEmpty),
        ]),
        new BzsDataGridTextFilter("note", BzsDataGridTextOperator.IsEmpty),
    ]);

    private static string DescribeRow(GridFlowRow row) => T($"记录 {row.Id}", $"Record {row.Id}");

    private static bool IsChinese => DemoCulture.IsChinese(CultureInfo.CurrentUICulture.Name);

    private static string T(string zh, string en) => IsChinese ? zh : en;

    private readonly record struct SavedView(string? Query, string? Layout);
}
