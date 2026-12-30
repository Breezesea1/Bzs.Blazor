using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Bzs.Blazor.Site.Client.Components;

internal static class AnalysisViewRazor
{
    internal static string Create(IReadOnlyList<GridFlowRow> rows, BzsGridQuery query, BzsGridLayout layout, bool chinese)
    {
        var caption = chinese ? "库存分析表" : "Stock analysis";
        var item = chinese ? "物品" : "Item";
        var amount = chinese ? "金额" : "Amount";
        var note = chinese ? "备注" : "Note";
        var record = chinese ? "记录" : "Record";
        var records = string.Join("\n", rows.Select(FormatRecord));

        return $$"""
            @using Bzs.Blazor

            <BzsDataGrid TItem="StockRow" Items="Rows" Caption="{{caption}}"
                         @bind-Query="_query" @bind-Layout="_layout" @bind-Selection="_selection"
                         ItemKey="static row => row.Id" RowAccessibleName="DescribeRow" PageSizeOptions="PageSizes"
                         ShowSearch="true" ShowColumnChooser="true" ShowResultSummary="true" ShowSelectAll="true"
                         RangeSelection="true" ReorderableColumns="true" FreezableColumns="true"
                         KeyboardNavigation="true" ShowCsvExport="true">
                <BzsDataGridColumn TItem="StockRow" Key="id" Title="ID" ValueSelector="static row => row.Id"
                                   Width="6rem" Hideable="false" Sortable="true" Sticky="BzsDataGridColumnSticky.Start" />
                <BzsDataGridColumn TItem="StockRow" Key="item" Title="{{item}}" ValueSelector="static row => row.Item"
                                   Width="12rem" Sortable="true" FilterKind="BzsDataGridFilterKind.Text" />
                <BzsDataGridColumn TItem="StockRow" Key="amount" Title="{{amount}}" ValueSelector="static row => row.Amount"
                                   Width="9rem" Sortable="true" FilterKind="BzsDataGridFilterKind.Number" Format="N2"
                                   Align="BzsDataGridAlignment.End" />
                <BzsDataGridColumn TItem="StockRow" Key="note" Title="{{note}}" ValueSelector="static row => row.Note"
                                   Width="13rem" FilterKind="BzsDataGridFilterKind.Text" />
            </BzsDataGrid>

            @code {
                private static readonly int[] PageSizes = [2, 4];
                private static readonly StockRow[] Rows =
                [
            {{records}}
                ];

                private BzsGridQuery _query = BzsGridViewSerializer.DeserializeQuery(
                    {{Literal(BzsGridViewSerializer.SerializeQuery(query))}});
                private BzsGridLayout _layout = BzsGridViewSerializer.DeserializeLayout(
                    {{Literal(BzsGridViewSerializer.SerializeLayout(layout))}});
                private BzsGridSelection<StockRow> _selection = new(BzsDataGridSelectionMode.Multiple);

                private static string DescribeRow(StockRow row) => $"{{record}} {row.Id}";

                private sealed record StockRow(int Id, string Item, decimal? Amount, string? Note);
            }
            """;
    }

    private static string FormatRecord(GridFlowRow row)
    {
        var amount = row.Amount is decimal value ? value.ToString(CultureInfo.InvariantCulture) + "m" : "null";
        return FormattableString.Invariant($"        new({row.Id}, {Literal(row.Item)}, {amount}, {Literal(row.Note)}),");
    }

    private static string Literal(string? value) => value is null
        ? "null"
        : $"\"{JsonEncodedText.Encode(value, JavaScriptEncoder.UnsafeRelaxedJsonEscaping)}\"";
}
