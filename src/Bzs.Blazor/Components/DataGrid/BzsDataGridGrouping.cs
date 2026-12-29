namespace Bzs.Blazor;

/// <summary>Defines the group key, heading, and initial expansion for a DataGrid.</summary>
public sealed class BzsDataGridGrouping<TItem>
{
    /// <summary>Creates a grouping from a typed selector. Null keys form their own group.</summary>
    public BzsDataGridGrouping(Func<TItem, object?> keySelector)
    {
        ArgumentNullException.ThrowIfNull(keySelector);
        KeySelector = keySelector;
    }

    /// <summary>Gets the selector for group identity.</summary>
    public Func<TItem, object?> KeySelector { get; }

    /// <summary>Gets an optional display label for each key.</summary>
    public Func<object?, string?>? LabelSelector { get; init; }

    /// <summary>Gets whether groups start expanded. Defaults to true.</summary>
    public bool InitiallyExpanded { get; init; } = true;
}
