namespace Bzs.Blazor;

/// <summary>Describes a DataGrid's accepted column overrides and optional column order.</summary>
public sealed class BzsGridLayout
{
    private readonly Dictionary<string, BzsGridColumnLayout> _columnsByKey;

    /// <summary>Creates a layout and snapshots its column overrides and order.</summary>
    public BzsGridLayout(IReadOnlyList<BzsGridColumnLayout>? columns = null, IReadOnlyList<string>? columnOrder = null)
    {
        var snapshot = columns?.ToArray() ?? [];
        _columnsByKey = new(StringComparer.Ordinal);
        foreach (var column in snapshot)
        {
            ArgumentNullException.ThrowIfNull(column, nameof(columns));
            if (!_columnsByKey.TryAdd(column.ColumnKey, column))
            {
                throw new ArgumentException($"Column '{column.ColumnKey}' has more than one layout override.", nameof(columns));
            }
        }

        Columns = Array.AsReadOnly(snapshot);
        var keys = columnOrder?.Select(key =>
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key, nameof(columnOrder));
            return key.Trim();
        }).ToArray() ?? [];
        if (keys.Distinct(StringComparer.Ordinal).Count() != keys.Length)
        {
            throw new ArgumentException("The column order must contain unique keys.", nameof(columnOrder));
        }

        ColumnOrder = Array.AsReadOnly(keys);
    }

    /// <summary>Gets the overrides keyed by column. Omitted properties use the column declaration.</summary>
    public IReadOnlyList<BzsGridColumnLayout> Columns { get; }

    /// <summary>Gets the explicit order. Unlisted columns follow in declaration order.</summary>
    public IReadOnlyList<string> ColumnOrder { get; }

    internal BzsGridColumnLayout? Find(string columnKey) => _columnsByKey.GetValueOrDefault(columnKey);
}

/// <summary>Describes the accepted width, visibility and frozen position of one column.</summary>
public sealed class BzsGridColumnLayout
{
    /// <summary>Creates sparse overrides for a column. Width, when provided, is in CSS pixels.</summary>
    public BzsGridColumnLayout(
        string columnKey,
        double? width = null,
        bool? visible = null,
        BzsDataGridColumnSticky? sticky = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(columnKey);
        if (width is double pixels && (!double.IsFinite(pixels) || pixels <= 0))
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        if (sticky is { } position && !Enum.IsDefined(position))
        {
            throw new ArgumentOutOfRangeException(nameof(sticky));
        }

        ColumnKey = columnKey.Trim();
        Width = width;
        Visible = visible;
        Sticky = sticky;
    }

    /// <summary>Gets the stable key of the column.</summary>
    public string ColumnKey { get; }

    /// <summary>Gets the width override in CSS pixels, or null to use the declared width.</summary>
    public double? Width { get; }

    /// <summary>Gets the visibility override, or null to use the declared visibility.</summary>
    public bool? Visible { get; }

    /// <summary>Gets the frozen position override, or null to use the declared position.</summary>
    public BzsDataGridColumnSticky? Sticky { get; }
}
