namespace Bzs.Blazor;

/// <summary>Describes a DataGrid's selection mode and accepted rows, including rows outside the current page.</summary>
/// <typeparam name="TItem">The row item type.</typeparam>
public sealed class BzsGridSelection<TItem>
{
    /// <summary>Creates a selection and snapshots its items.</summary>
    public BzsGridSelection(BzsDataGridSelectionMode mode = BzsDataGridSelectionMode.None, IReadOnlyList<TItem>? items = null)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode));
        }

        var snapshot = items?.ToArray() ?? [];
        if ((mode == BzsDataGridSelectionMode.None && snapshot.Length > 0)
            || (mode == BzsDataGridSelectionMode.Single && snapshot.Length > 1))
        {
            throw new ArgumentException("The selected item count exceeds what the selection mode allows.", nameof(items));
        }

        Mode = mode;
        Items = Array.AsReadOnly(snapshot);
    }

    /// <summary>Gets the accepted selection mode.</summary>
    public BzsDataGridSelectionMode Mode { get; }

    /// <summary>Gets the selected rows. The grid matches them by its configured item key.</summary>
    public IReadOnlyList<TItem> Items { get; }
}
