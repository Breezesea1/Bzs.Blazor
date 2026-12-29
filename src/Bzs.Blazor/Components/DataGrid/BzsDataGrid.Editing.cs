using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private EditDraft? _editDraft;
    private (object ItemKey, string ColumnKey, IEqualityComparer<object?> Comparer)? _editOrigin;
    private string? _editFocus;
    private BzsCurrentProviderCall<BzsDataGridEditResult>? _editCall;
    private BzsDataGridEditMode? _editMode;
    private bool _editBusy;
    private object? _editReviewKey;

    /// <summary>Gets or sets the optional DataGrid editing configuration. Editing requires ItemKey.</summary>
    [Parameter]
    public BzsDataGridEditing<TItem>? Editing { get; set; }

    private string EditRegionId => $"{_instanceId}-editor";
    private string EditOriginId => $"{_instanceId}-edit-origin";
    private string EditSaveId => $"{_instanceId}-edit-save";
    private string EditInputId(string key) => $"{EditRegionId}-{Uri.EscapeDataString(key)}-input";
    private string EditErrorId(string key) => $"{EditInputId(key)}-error";

    private void SynchronizeEditingParameters()
    {
        if (Editing is { } editing && (ItemKey is null || !Enum.IsDefined(editing.Mode)
            || (editing.Mode == BzsDataGridEditMode.Batch ? editing.SaveBatchAsync is null : editing.SaveAsync is null)))
        {
            throw new InvalidOperationException("DataGrid editing requires ItemKey and a save callback for the configured mode.");
        }
        if (_editMode != Editing?.Mode || !ReferenceEquals(Provider, _sessionProvider))
        {
            ResetEditing();
        }
        _editMode = Editing?.Mode;
    }

    private void ResetEditing()
    {
        EndEdit(restoreFocus: false);
        _editOrigin = null;
        _editReviewKey = null;
        ResetBatch();
    }

    private void ReconcileEditingKeys()
    {
        if (_editDraft is null && _batchDrafts.Count == 0)
        {
            return;
        }

        // A later page may be the first one where a replacement comparer changes a draft's identity.
        var comparer = KeyComparer;
        object[]? rowKeys = null;
        if ((_editDraft is { } active && HasConflict(active)) || _batchDrafts.Any(HasConflict))
        {
            ResetEditing();
        }

        bool HasConflict(EditDraft draft)
        {
            if (ReferenceEquals(draft.Comparer, comparer))
            {
                return false;
            }

            bool MatchChanged(object? key) =>
                draft.Comparer.Equals(draft.Key, key) != comparer.Equals(draft.Key, key);

            rowKeys ??= (TreeChildren is null ? SourceItems : EnumerateTreeItems(SourceItems))
                .Select(GetItemKey).ToArray();
            return rowKeys.Any(MatchChanged)
                || _batchDrafts.Any(other => MatchChanged(other.Key))
                || (_editOrigin is { } origin && MatchChanged(origin.ItemKey));
        }
    }

    private bool CanEditColumn(BzsDataGridColumn<TItem> column) =>
        RendererInfo.IsInteractive && Editing is not null && column.EditorTemplate is not null;

    private bool IsEditOrigin(TItem item, BzsDataGridColumn<TItem> column)
    {
        if (_editOrigin is not { } origin || origin.ColumnKey != column.EffectiveKey)
        {
            return false;
        }

        var key = GetItemKey(item);
        var comparer = KeyComparer;
        return comparer.Equals(origin.ItemKey, key)
            && (ReferenceEquals(origin.Comparer, comparer) || origin.Comparer.Equals(origin.ItemKey, key));
    }

    private void BeginEdit(TItem item, BzsDataGridColumn<TItem> column, int rowIndex)
    {
        if (_editDraft is not null || BatchBusy || ControlsDisabled || !CanEditColumn(column))
        {
            return;
        }

        var itemKey = GetItemKey(item);
        var columnKey = column.EffectiveKey;
        var staged = IsBatchEditing ? FindBatchDraft(itemKey) : null;
        var draft = staged?.Copy() ?? new EditDraft(itemKey, item, GetRowOrdinal(rowIndex), KeyComparer);
        IEnumerable<BzsDataGridColumn<TItem>> fields = Editing?.Mode != BzsDataGridEditMode.Cell
            ? _columns.Where(field => field.EditorTemplate is not null) : [column];
        foreach (var field in fields)
        {
            var key = field.EffectiveKey;
            if (!draft.Values.ContainsKey(key))
            {
                var original = field.ValueSelector?.Invoke(draft.Item);
                draft.OriginalValues.Add(key, original);
                draft.Values.Add(key, original);
            }
        }
        _editDraft = draft;
        _editReviewKey = null;
        _editOrigin = (itemKey, columnKey, KeyComparer);
        _editFocus = EditInputId(columnKey);
    }

    private BzsDataGridEditorContext<TItem> GetEditorContext(EditDraft draft, string key) => new(
        draft.Item, draft.Values[key], EventCallback.Factory.Create<object?>(this, value => SetDraftValue(draft, key, value)),
        EditInputId(key), draft.Errors.Any(error => error.ColumnKey == key) ? EditErrorId(key) : null, _editBusy);

    private void SetDraftValue(EditDraft draft, string key, object? value)
    {
        if (!_editBusy && ReferenceEquals(draft, _editDraft))
        {
            draft.Values[key] = value;
        }
    }

    private async Task SaveEditAsync()
    {
        if (_editBusy || _editDraft is not { } draft || Editing is not { } editing)
        {
            return;
        }

        var change = draft.Snapshot();
        if (editing.Validate?.Invoke(change) is { Count: > 0 } errors)
        {
            ShowEditErrors(draft, errors);
            return;
        }

        if (IsBatchEditing)
        {
            StageEdit(draft);
            EndEdit();
            return;
        }

        _editBusy = true;
        draft.Errors = [];
        _editCall ??= new();
        var outcome = await _editCall.RunAsync(token => new(editing.SaveAsync!(change, token)));
        if (_disposed || !ReferenceEquals(draft, _editDraft))
        {
            return;
        }

        _editBusy = false;
        switch (outcome)
        {
            case BzsCurrentProviderCallOutcome<BzsDataGridEditResult>.Succeeded { Value.Errors.Count: 0 }:
                EndEdit();
                break;
            case BzsCurrentProviderCallOutcome<BzsDataGridEditResult>.Succeeded { Value: { } result }:
                ShowEditErrors(draft, result.Errors);
                break;
            case BzsCurrentProviderCallOutcome<BzsDataGridEditResult>.Failed:
            case BzsCurrentProviderCallOutcome<BzsDataGridEditResult>.Succeeded:
                ShowEditErrors(draft, [new(null, GridLocalizer["EditFailed"].Value)]);
                break;
        }
    }

    private void ShowEditErrors(EditDraft draft, IReadOnlyList<BzsDataGridEditError> errors)
    {
        draft.Errors = errors.ToArray();
        var firstField = _columns.FirstOrDefault(column => column.EditorTemplate is not null
            && draft.Values.ContainsKey(column.EffectiveKey)
            && errors.Any(error => error.ColumnKey == column.EffectiveKey));
        _editFocus = firstField is null ? EditSaveId : EditInputId(firstField.EffectiveKey);
    }

    private bool IsDraftField(EditDraft draft, string? key) => key is not null && draft.Values.ContainsKey(key)
        && FindColumn(key)?.EditorTemplate is not null;

    private void CancelEdit() => EndEdit();

    private void HandleEditKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape")
        {
            EndEdit();
        }
    }

    private void EndEdit(bool restoreFocus = true)
    {
        if (_editDraft is null)
        {
            return;
        }

        _editCall?.Cancel();
        _editDraft = null;
        _editBusy = false;
        _editFocus = restoreFocus ? EditOriginId : null;
    }

    private async ValueTask SynchronizeEditFocusAsync()
    {
        if (_editFocus is { } id)
        {
            _editFocus = null;
            await GetInterop().TryInvokeVoidAsync("focusGridEdit", _tableReference, EditRegionId, id, id == EditOriginId);
        }
    }

    private sealed class EditDraft(object key, TItem item, long ordinal, IEqualityComparer<object?> comparer)
    {
        public object Key { get; } = key;
        public IEqualityComparer<object?> Comparer { get; } = comparer;
        public TItem Item { get; } = item;
        public long Ordinal { get; } = ordinal;
        public Dictionary<string, object?> OriginalValues { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, object?> Values { get; } = new(StringComparer.Ordinal);
        public IReadOnlyList<BzsDataGridEditError> Errors { get; set; } = [];
        public BzsDataGridBatchStatus? Status { get; set; }

        public EditDraft Copy()
        {
            var copy = new EditDraft(Key, Item, Ordinal, Comparer) { Errors = Errors, Status = Status };
            foreach (var field in OriginalValues)
            {
                copy.OriginalValues.Add(field.Key, field.Value);
                copy.Values.Add(field.Key, Values[field.Key]);
            }
            return copy;
        }

        public BzsDataGridEditChange<TItem> Snapshot() => new(Key, Item,
            new ReadOnlyDictionary<string, object?>(new Dictionary<string, object?>(Values, StringComparer.Ordinal)));
    }
}
