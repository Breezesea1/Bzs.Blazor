using System.Text;

namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private CancellationTokenSource? _downloadCancellation;
    private BzsDataGridCsvScope _csvScope;
    private bool _exportError;

    /// <summary>Gets or sets whether the toolbar exposes CSV scope and download controls.</summary>
    [Parameter]
    public bool ShowCsvExport { get; set; }

    /// <summary>Gets or sets a callback for a failed download or export started from the toolbar.</summary>
    [Parameter]
    public EventCallback<Exception> CsvExportFailed { get; set; }

    /// <summary>Creates CSV from a snapshot of the visible export columns and requested rows.</summary>
    /// <remarks>
    /// Template-only columns require an export text selector. Full queries in provider mode require
    /// <see cref="IBzsDataGridExportProvider{TItem}" /> and use the last successfully displayed query.
    /// </remarks>
    public async Task<string> ExportCsvAsync(BzsDataGridCsvScope scope, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(scope))
        {
            throw new ArgumentOutOfRangeException(nameof(scope));
        }
        cancellationToken.ThrowIfCancellationRequested();

        var columns = VisibleColumns.Where(static column => column.CanExport).Select(static column =>
            (Title: column.EffectiveTitle ?? column.EffectiveAccessibleName!, Text: column.CreateExportSelector())).ToArray();
        if (columns.Length == 0)
        {
            throw new InvalidOperationException("The DataGrid has no visible columns with export values.");
        }
        if (ControlsDisabled || Provider is not null && AcceptedRequest is null)
        {
            throw new InvalidOperationException("Wait for an accepted DataGrid result before exporting.");
        }

        var csv = new StringBuilder();
        AppendCsvRecord(csv, columns.Select(static column => column.Title));
        if (scope == BzsDataGridCsvScope.CurrentView || Provider is null)
        {
            var rows = scope == BzsDataGridCsvScope.CurrentView ? Rows : SortedItems;
            foreach (var row in rows)
            {
                cancellationToken.ThrowIfCancellationRequested();
                AppendCsvRecord(csv, columns.Select(column => column.Text(row)));
            }
        }
        else if (Provider is IBzsDataGridExportProvider<TItem> provider)
        {
            await foreach (var row in provider.GetExportRowsAsync(AcceptedRequest!, cancellationToken)
                .WithCancellation(cancellationToken))
            {
                cancellationToken.ThrowIfCancellationRequested();
                AppendCsvRecord(csv, columns.Select(column => column.Text(row)));
            }
        }
        else
        {
            throw new InvalidOperationException("The DataGrid provider does not support full-query export.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return csv.ToString();
    }

    private static void AppendCsvRecord(StringBuilder csv, IEnumerable<string?> fields)
    {
        var first = true;
        foreach (var value in fields)
        {
            if (!first)
            {
                csv.Append(',');
            }

            csv.Append('"');
            if (!string.IsNullOrEmpty(value))
            {
                var leading = value.AsSpan().TrimStart();
                if (value[0] is '\t' or '\r' or '\n'
                    || (!leading.IsEmpty && leading[0] is '=' or '+' or '-' or '@'))
                {
                    csv.Append('\'');
                }
                csv.Append(value.Replace("\"", "\"\"", StringComparison.Ordinal));
            }
            csv.Append('"');
            first = false;
        }
        csv.Append("\r\n");
    }

    private bool CanExportFullQuery => Provider is null || Provider is IBzsDataGridExportProvider<TItem>;

    private BzsDataGridCsvScope SelectedCsvScope
    {
        get => CanExportFullQuery ? _csvScope : BzsDataGridCsvScope.CurrentView;
        set => _csvScope = value;
    }

    private string CsvColumnDescription => GridLocalizer["CsvColumns",
        string.Join(", ", VisibleColumns.Where(static column => column.CanExport)
            .Select(static column => column.EffectiveTitle ?? column.EffectiveAccessibleName))].Value;

    private async Task DownloadCsvAsync()
    {
        if (_disposed || _downloadCancellation is not null)
        {
            return;
        }
        using var cancellation = new CancellationTokenSource();
        _downloadCancellation = cancellation;
        _exportError = false;
        try
        {
            var csv = await ExportCsvAsync(SelectedCsvScope, cancellation.Token);
            if (!await GetInterop().TryInvokeVoidAsync("downloadCsv", cancellation.Token, csv))
            {
                cancellation.Token.ThrowIfCancellationRequested();
                throw new InvalidOperationException("The CSV download could not be started.");
            }
        }
        catch (Exception error) when (!cancellation.IsCancellationRequested)
        {
            _exportError = true;
            await CsvExportFailed.InvokeAsync(error);
        }
        catch (Exception) when (cancellation.IsCancellationRequested)
        {
        }
        finally
        {
            _downloadCancellation = null;
        }
    }
}
