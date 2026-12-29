using System.Globalization;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor.Examples.OpticalEdit;

public sealed partial class OpticalEditWorkbench
{
    private const int RecordCount = 2048;
    private const int MinimumNoteLength = 4;
    private static readonly BzsGridVirtualization Window = new(viewportHeight: 280, rowHeight: 48, overscan: 3);
    private static readonly BzsOpticalSource Scene = BzsOpticalSource.Gradient("#293876", "#7698bd");
    private readonly string _formName = $"inspection-{Guid.NewGuid():N}";
    private readonly string _noteId = $"inspection-note-{Guid.NewGuid():N}";
    private Inspection[] _rows = Enumerable.Range(1, RecordCount)
        .Select(static id => new Inspection(id, "", InspectionStatus.Pending))
        .ToArray();
    private BzsGridSelection<Inspection> _selection = new(BzsDataGridSelectionMode.Multiple);
    private BzsGridLayout _layout = new();
    private Draft? _draft;
    private EditContext? _editContext;
    private ValidationMessageStore? _messages;
    private int _saves;
    private int _savedId;
    private bool _interactive;
    private bool _glassEnabled = true;
    private bool _sourceAvailable = true;

    private static IReadOnlyList<BzsSelectOption<InspectionStatus>> Statuses =>
    [
        new(InspectionStatus.Pending, StatusLabel(InspectionStatus.Pending)),
        new(InspectionStatus.Approved, StatusLabel(InspectionStatus.Approved)),
        new(InspectionStatus.OnHold, StatusLabel(InspectionStatus.OnHold)),
    ];

    private string SaveResult => _saves == 0
        ? T("已接受的保存次数：0。", "Accepted saves: 0.")
        : T($"已保存记录 {_savedId}。已接受的保存次数：{_saves}。", $"Record {_savedId} saved. Accepted saves: {_saves}.");

    private string SourceAction => _sourceAvailable
        ? T("移除光学背景", "Remove optical background")
        : T("恢复光学背景", "Restore optical background");

    internal static string T(string chinese, string english) =>
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? chinese : english;

    private static string SelectionName(Inspection row) => T($"选择记录 {row.Id}", $"Select record {row.Id}");
    private static string EditName(int id) => T($"编辑记录 {id}", $"Edit record {id}");

    private static string StatusLabel(InspectionStatus status) => status switch
    {
        InspectionStatus.Pending => T("待检验", "Pending"),
        InspectionStatus.Approved => T("已通过", "Approved"),
        _ => T("暂缓", "On hold"),
    };

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _interactive = true;
            StateHasChanged();
        }
    }

    private void OpenEditor(Inspection row)
    {
        _sourceAvailable = true;
        _draft = new(row.Id, row.Note, row.Status);
        _editContext = new(_draft);
    }

    private void OnDialogChanged(bool open)
    {
        if (!open)
        {
            CloseEditor();
        }
    }

    private void CloseEditor()
    {
        _draft = null;
        _editContext = null;
        _messages = null;
    }

    private void ToggleSource() => _sourceAvailable = !_sourceAvailable;

    private void HandleSourceShortcut(KeyboardEventArgs args)
    {
        if (args.AltKey && !args.CtrlKey && !args.MetaKey && !args.ShiftKey && !args.Repeat
            && string.Equals(args.Key, "l", StringComparison.OrdinalIgnoreCase))
        {
            ToggleSource();
        }
    }

    private void RevalidateNote()
    {
        if (_draft is { } draft && _editContext is { } context && _messages is not null)
        {
            ValidateNote(draft, context);
        }
    }

    private bool ValidateNote(Draft draft, EditContext context)
    {
        _messages ??= new(context);
        var note = context.Field(nameof(Draft.Note));
        _messages.Clear(note);
        var valid = draft.Note?.Trim().Length >= MinimumNoteLength;
        if (!valid)
        {
            _messages.Add(note, T("备注至少需要 4 个字符。", "Enter at least 4 characters for the note."));
        }
        context.NotifyValidationStateChanged();
        return valid;
    }

    private void Save(EditContext context)
    {
        if (_draft is not { } draft || context != _editContext || !ValidateNote(draft, context))
        {
            return;
        }

        var saved = new Inspection(draft.Id, draft.Note!.Trim(), draft.Status);
        _rows = _rows.Select(row => row.Id == saved.Id ? saved : row).ToArray();
        _selection = new(_selection.Mode,
            _selection.Items.Select(row => row.Id == saved.Id ? saved : row).ToArray());
        _savedId = saved.Id;
        _saves++;
        CloseEditor();
    }

    private sealed record Inspection(int Id, string Note, InspectionStatus Status);

    private sealed class Draft(int id, string note, InspectionStatus status)
    {
        internal int Id { get; } = id;
        internal string? Note { get; set; } = note;
        internal InspectionStatus Status { get; set; } = status;
    }

    private enum InspectionStatus { Pending, Approved, OnHold }
}
