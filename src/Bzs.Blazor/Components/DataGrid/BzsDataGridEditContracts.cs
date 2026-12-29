namespace Bzs.Blazor;

/// <summary>Determines the extent of a grid edit.</summary>
public enum BzsDataGridEditMode
{
    /// <summary>Edits one cell at a time.</summary>
    Cell,

    /// <summary>Submits all editable fields of one row together.</summary>
    Row,

    /// <summary>Stages complete row edits for review and batch submission.</summary>
    Batch,
}

/// <summary>Configures the validation and saving of DataGrid drafts.</summary>
public sealed record BzsDataGridEditing<TItem>
{
    /// <summary>Gets the extent of an edit.</summary>
    public BzsDataGridEditMode Mode { get; init; }

    /// <summary>Validates a draft before the grid submits it.</summary>
    public Func<BzsDataGridEditChange<TItem>, IReadOnlyList<BzsDataGridEditError>>? Validate { get; init; }

    /// <summary>Saves a validated change. The application replaces or refreshes accepted rows on success.</summary>
    public Func<BzsDataGridEditChange<TItem>, CancellationToken, Task<BzsDataGridEditResult>>? SaveAsync { get; init; }

    /// <summary>Submits a batch and returns one outcome for each proposed key, in any order.</summary>
    public Func<IReadOnlyList<BzsDataGridEditChange<TItem>>, CancellationToken, Task<IReadOnlyList<BzsDataGridBatchOutcome>>>? SaveBatchAsync { get; init; }
}

/// <summary>The application's disposition for one row in a batch.</summary>
public enum BzsDataGridBatchStatus
{
    /// <summary>The application accepted the row. The grid removes it from the pending batch.</summary>
    Accepted,

    /// <summary>The row conflicts with accepted data and remains available for correction.</summary>
    Conflict,

    /// <summary>The operation failed for this row and its draft remains available for retry.</summary>
    Failed,
}

/// <summary>The result for a single row in a batch submission.</summary>
/// <param name="ItemKey">The stable key of the submitted row.</param>
/// <param name="Status">The disposition of the row.</param>
/// <param name="Errors">Optional messages for the draft or its fields.</param>
public sealed record BzsDataGridBatchOutcome(object ItemKey, BzsDataGridBatchStatus Status,
    IReadOnlyList<BzsDataGridEditError>? Errors = null);

/// <summary>A proposed edit keyed to the original record.</summary>
/// <param name="ItemKey">The stable key of the record.</param>
/// <param name="OriginalItem">The record originally presented when editing began.</param>
/// <param name="Values">The proposed editor values by column key.</param>
public sealed record BzsDataGridEditChange<TItem>(object ItemKey, TItem OriginalItem, IReadOnlyDictionary<string, object?> Values);

/// <summary>A validation or save error associated with a column or the whole draft.</summary>
/// <param name="ColumnKey">The affected column key, or null for the whole draft.</param>
/// <param name="Message">The error to display to the user.</param>
public sealed record BzsDataGridEditError(string? ColumnKey, string Message);

/// <summary>The outcome of saving a grid edit.</summary>
public sealed record BzsDataGridEditResult
{
    /// <summary>Creates an accepted result.</summary>
    public BzsDataGridEditResult() : this([]) { }

    /// <summary>Creates a result with errors that the user can correct before retrying.</summary>
    public BzsDataGridEditResult(IReadOnlyList<BzsDataGridEditError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        Errors = Array.AsReadOnly(errors.ToArray());
    }

    /// <summary>Gets the errors, if any. An empty list indicates acceptance.</summary>
    public IReadOnlyList<BzsDataGridEditError> Errors { get; }
}

/// <summary>Provides one editor with its draft value and accessibility identifiers.</summary>
public sealed class BzsDataGridEditorContext<TItem>
{
    internal BzsDataGridEditorContext(TItem item, object? value, EventCallback<object?> valueChanged,
        string inputId, string? errorId, bool busy)
    {
        Item = item;
        Value = value;
        ValueChanged = valueChanged;
        InputId = inputId;
        ErrorId = errorId;
        Busy = busy;
    }

    /// <summary>Gets the original record, for read-only use by the template.</summary>
    public TItem Item { get; }

    /// <summary>Gets the current draft value.</summary>
    public object? Value { get; }

    /// <summary>Updates the draft without changing the original record.</summary>
    public EventCallback<object?> ValueChanged { get; }

    /// <summary>Gets the ID to apply to the focusable input.</summary>
    public string InputId { get; }

    /// <summary>Gets the ID of the associated validation message, if present.</summary>
    public string? ErrorId { get; }

    /// <summary>Gets whether saving is in progress.</summary>
    public bool Busy { get; }
}
