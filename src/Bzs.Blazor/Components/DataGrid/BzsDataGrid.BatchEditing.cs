using System.Globalization;

namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private readonly List<EditDraft> _batchDrafts = [];
    private readonly List<object> _batchAccepted = [];
    private BzsCurrentProviderCall<IReadOnlyList<BzsDataGridBatchOutcome>>? _batchCall;
    private EditDraft[]? _batchSubmission;

    private bool IsBatchEditing => Editing?.Mode == BzsDataGridEditMode.Batch;
    private bool BatchBusy => _batchSubmission is not null;
    private string BatchReviewId => $"{_instanceId}-edit-review";

    private EditDraft? FindBatchDraft(object key) => _batchDrafts.Find(draft => KeyComparer.Equals(draft.Key, key));

    private void StageEdit(EditDraft draft)
    {
        draft.Errors = [];
        draft.Status = null;
        var previous = FindBatchDraft(draft.Key);
        var changed = draft.Values.Any(field => !Equals(field.Value, draft.OriginalValues[field.Key]));
        if (previous is null)
        {
            if (changed)
            {
                _batchDrafts.Add(draft);
            }
        }
        else if (changed)
        {
            _batchDrafts[_batchDrafts.IndexOf(previous)] = draft;
        }
        else
        {
            DiscardEdit(previous);
        }
    }

    private void ReviseEdit(EditDraft draft)
    {
        if (_editDraft is not null || BatchBusy || !_batchDrafts.Contains(draft))
        {
            return;
        }
        _editOrigin = null;
        _editReviewKey = draft.Key;
        _editDraft = draft.Copy();
        var field = _columns.FirstOrDefault(column => column.EditorTemplate is not null && draft.Values.ContainsKey(column.EffectiveKey)
            && draft.Errors.Any(error => error.ColumnKey == column.EffectiveKey))
            ?? _columns.FirstOrDefault(column => column.EditorTemplate is not null && draft.Values.ContainsKey(column.EffectiveKey));
        _editFocus = field is null ? EditSaveId : EditInputId(field.EffectiveKey);
    }

    private void DiscardEdit(EditDraft draft)
    {
        if (!BatchBusy && _batchDrafts.Remove(draft))
        {
            _editFocus = BatchReviewId;
        }
    }

    private async Task SaveBatchAsync()
    {
        if (BatchBusy || _editDraft is not null || _batchDrafts.Count == 0 || Editing?.SaveBatchAsync is not { } save)
        {
            return;
        }

        var drafts = _batchDrafts.ToArray();
        var changes = drafts.Select(draft => draft.Snapshot()).ToArray();
        var valid = true;
        for (var index = 0; index < changes.Length; index++)
        {
            if (Editing.Validate?.Invoke(changes[index]) is { Count: > 0 } errors)
            {
                drafts[index].Errors = errors.ToArray();
                valid = false;
            }
        }
        _editFocus = BatchReviewId;
        if (!valid)
        {
            return;
        }

        var comparer = KeyComparer;
        _batchSubmission = drafts;
        _batchCall ??= new();
        var outcome = await _batchCall.RunAsync(token => new(save(Array.AsReadOnly(changes), token)));
        if (_disposed || !ReferenceEquals(_batchSubmission, drafts))
        {
            return;
        }

        _batchSubmission = null;
        _batchAccepted.Clear();
        var results = outcome is BzsCurrentProviderCallOutcome<IReadOnlyList<BzsDataGridBatchOutcome>>.Succeeded succeeded
            ? succeeded.Value?.ToLookup(result => result.ItemKey, comparer) : null;
        foreach (var draft in drafts)
        {
            var matches = results?[draft.Key];
            var result = matches?.Count() == 1 ? matches.Single() : null;
            if (result is not null && !draft.Comparer.Equals(draft.Key, result.ItemKey))
            {
                result = null;
            }
            if (result?.Status == BzsDataGridBatchStatus.Accepted)
            {
                _batchDrafts.Remove(draft);
                _batchAccepted.Add(draft.Key);
            }
            else
            {
                draft.Status = result?.Status == BzsDataGridBatchStatus.Conflict
                    ? BzsDataGridBatchStatus.Conflict : BzsDataGridBatchStatus.Failed;
                draft.Errors = result?.Errors is { Count: > 0 } errors ? errors.ToArray()
                    : [new(null, GridLocalizer[draft.Status == BzsDataGridBatchStatus.Conflict ? "BatchConflictHelp" : "EditFailed"].Value)];
            }
        }
        _editFocus = BatchReviewId;
    }

    private void ResetBatch()
    {
        _batchSubmission = null;
        _batchCall?.Cancel();
        _batchDrafts.Clear();
        _batchAccepted.Clear();
    }

    private string DescribeBatchValue(object? value) => Convert.ToString(value, CultureInfo.CurrentCulture) is { Length: > 0 } text
        ? text : GridLocalizer["BatchEmpty"].Value;
}
