namespace Bzs.Blazor;

public sealed partial class BzsDataGrid<TItem>
{
    private ElementReference _keyboardFeedback;
    private bool _keyboardInterop;

    /// <summary>Gets or sets whether table cells support arrow navigation and copying their displayed text.</summary>
    [Parameter]
    public bool KeyboardNavigation { get; set; }

    private bool InteractiveKeyboard => KeyboardNavigation && RendererInfo.IsInteractive;
    private string KeyboardInstructionsId => $"{_instanceId}-keyboard";
    private string GetColumnHeaderId(BzsDataGridColumn<TItem> column) =>
        Normalize(column.Id) ?? $"{_instanceId}-column-{Uri.EscapeDataString(column.EffectiveKey)}";

    private IReadOnlyDictionary<string, object> GetHeaderAttributes(BzsDataGridColumn<TItem> column, bool firstColumn) =>
        column.BuildHeaderAttributes(
            GetSortDirection(column),
            InteractiveKeyboard ? GetColumnHeaderId(column) : null,
            InteractiveKeyboard ? (firstColumn ? "0" : "-1") : null);

    private async ValueTask SynchronizeKeyboardAsync()
    {
        if (InteractiveKeyboard)
        {
            _keyboardInterop = true;
            await GetInterop().TryInvokeVoidAsync("applyKeyboard", _tableReference, _keyboardFeedback);
        }
        else if (_keyboardInterop)
        {
            _keyboardInterop = false;
            await GetInterop().TryInvokeVoidAsync("disposeKeyboard", _tableReference);
        }
    }
}
