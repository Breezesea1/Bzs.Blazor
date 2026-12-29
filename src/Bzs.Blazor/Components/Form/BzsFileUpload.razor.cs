using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Bzs.Blazor.Components.Form;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Bzs.Blazor;

/// <summary>Renders native file selection with metadata validation and EditContext integration.</summary>
public sealed partial class BzsFileUpload : BzsInputBase<IReadOnlyList<IBrowserFile>>, IAsyncDisposable
{
    private static readonly IReadOnlyDictionary<string, object> RetainedPickerAttributes =
        new Dictionary<string, object> { ["hidden"] = true, ["disabled"] = true };

    private const string ModulePath = "./_content/Bzs.Blazor/Components/Form/BzsFileUpload.razor.js";
    private ElementReference _root;
    private BzsJsModule? _interop;
    private bool _attached;
    private bool _disposed;

    [Inject] private IJSRuntime JsRuntime { get; set; } = default!;
    [Inject] private ILoggerFactory? LoggerFactory { get; set; }

    private readonly List<Picker> _pickers = [new()];
    private EditContext? _subscribedEditContext;
    private IReadOnlyList<IBrowserFile>? _rejectedSelection;

    [Inject]
    private IStringLocalizer<BzsFileUploadResources> UploadLocalizer { get; set; } = default!;

    /// <summary>Gets or sets whether the browser may select more than one file.</summary>
    [Parameter] public bool Multiple { get; set; }

    /// <summary>Gets or sets the browser accept filter, such as <c>image/*,.pdf</c>.</summary>
    [Parameter] public string? Accept { get; set; }

    /// <summary>Gets or sets the maximum number of selected files. Null means no additional limit.</summary>
    [Parameter] public int? MaximumFileCount { get; set; }

    /// <summary>Gets or sets the maximum size in bytes for each selected file.</summary>
    [Parameter] public long? MaximumFileSize { get; set; }

    /// <summary>Gets or sets the maximum combined size in bytes for the selection.</summary>
    [Parameter] public long? MaximumTotalSize { get; set; }

    /// <summary>Gets or sets consumer-owned progress values keyed by the selected browser file.</summary>
    [Parameter] public IReadOnlyDictionary<IBrowserFile, double?>? Progress { get; set; }

    /// <summary>Gets or sets the callback raised after a browser selection is applied.</summary>
    [Parameter] public EventCallback<IReadOnlyList<IBrowserFile>> SelectionChanged { get; set; }

    /// <summary>Gets or sets the callback raised after a selected file is removed.</summary>
    [Parameter] public EventCallback<IBrowserFile> FileRemoved { get; set; }

    /// <summary>Gets or sets the callback raised after the selection is cleared.</summary>
    [Parameter] public EventCallback Cleared { get; set; }

    /// <summary>Gets or sets a template for each selected file.</summary>
    [Parameter] public RenderFragment<IBrowserFile>? FileTemplate { get; set; }

    /// <summary>Gets or sets a template rendered when there are no selected files.</summary>
    [Parameter] public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>Gets or sets the empty-selection text.</summary>
    [Parameter] public string? EmptyText { get; set; }

    /// <summary>Gets or sets the selected-files accessible name.</summary>
    [Parameter] public string? FilesLabel { get; set; }

    /// <summary>Gets or sets the progress accessible name.</summary>
    [Parameter] public string? ProgressLabel { get; set; }

    /// <summary>Gets or sets the remove command text.</summary>
    [Parameter] public string? RemoveText { get; set; }

    /// <summary>Gets or sets the clear command text.</summary>
    [Parameter] public string? ClearText { get; set; }

    /// <summary>Gets or sets the required validation message.</summary>
    [Parameter] public string? RequiredValidationMessage { get; set; }

    /// <summary>Gets or sets the maximum-count validation message. The <c>{0}</c> token is replaced with the limit.</summary>
    [Parameter] public string? MaximumFileCountValidationMessage { get; set; }

    /// <summary>Gets or sets the per-file-size validation message. The <c>{0}</c> token is replaced with the limit.</summary>
    [Parameter] public string? MaximumFileSizeValidationMessage { get; set; }

    /// <summary>Gets or sets the total-size validation message. The <c>{0}</c> token is replaced with the limit.</summary>
    [Parameter] public string? MaximumTotalSizeValidationMessage { get; set; }

    /// <summary>Gets or sets the message when a file does not match <see cref="Accept"/>.</summary>
    [Parameter] public string? FileTypeValidationMessage { get; set; }

    private IReadOnlyList<IBrowserFile> SelectedFiles => Value ?? Array.Empty<IBrowserFile>();
    private string EffectiveEmptyText => GetText(EmptyText, "FileUploadEmpty");
    private string EffectiveFilesLabel => GetText(FilesLabel, "FileUploadFilesLabel");
    private string EffectiveProgressLabel => GetText(ProgressLabel, "FileUploadProgressLabel");
    private string EffectiveRemoveText => GetText(RemoveText, "FileUploadRemove");
    private string EffectiveClearText => GetText(ClearText, "FileUploadClear");
    private Picker ActivePicker => _pickers[0];

    // A parent can remove, reorder or decline files. Match browser handles by
    // identity, including when different files have the same name and size.
    private string? NativeSelection
    {
        get
        {
            if (_pickers.Count == 1 || SelectedFiles.Count == 0)
            {
                return null;
            }

            var positions = new Dictionary<IBrowserFile, string>(ReferenceEqualityComparer.Instance);
            for (var picker = 1; picker < _pickers.Count; picker++)
            {
                var files = _pickers[picker].Files;
                for (var index = 0; index < files.Count; index++)
                {
                    positions[files[index]] = FormattableString.Invariant($"{picker}:{index}");
                }
            }

            return string.Join(',', SelectedFiles.Where(positions.ContainsKey).Select(file => positions[file]));
        }
    }

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-file-upload__input", "file", supportsReadOnly: false),
                StringComparer.OrdinalIgnoreCase);
            attributes.Remove("accept");
            attributes.Remove("multiple");
            attributes["data-bzs-file-picker"] = "true";

            // The accepted list can be backed by a different input element.
            if (SelectedFiles.Count > 0)
            {
                attributes.Remove("required");
            }

            if (!string.IsNullOrWhiteSpace(Accept))
            {
                attributes["accept"] = Accept.Trim();
            }

            if (Multiple)
            {
                attributes["multiple"] = "multiple";
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(
        string? value,
        out IReadOnlyList<IBrowserFile> result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = Array.Empty<IBrowserFile>();
        validationErrorMessage = null;
        return true;
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        PruneUnusedPickers();

        if (MaximumFileCount is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumFileCount),
                MaximumFileCount,
                "MaximumFileCount must be greater than zero when specified.");
        }

        if (MaximumFileSize is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumFileSize),
                MaximumFileSize,
                "MaximumFileSize must be greater than zero when specified.");
        }

        if (MaximumTotalSize is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MaximumTotalSize),
                MaximumTotalSize,
                "MaximumTotalSize must be greater than zero when specified.");
        }

        if (Progress is not null && Progress.Values.Any(static value =>
            value is double progress && (!double.IsFinite(progress) || progress < 0 || progress > 100)))
        {
            throw new ArgumentOutOfRangeException(
                nameof(Progress),
                Progress,
                "Progress values must be null or finite values from 0 through 100.");
        }

        if (EditContext is not null && _subscribedEditContext is null)
        {
            _subscribedEditContext = EditContext;
            _subscribedEditContext.OnValidationRequested += OnValidationRequested;
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _attached || !RendererInfo.IsInteractive)
        {
            return;
        }

        _interop ??= new BzsJsModule(JsRuntime, ModulePath, LoggerFactory,
            new BzsJsModuleOptions(TreatInvalidOperationDuringImportAsTransient: true));
        _attached = await _interop.TryInvokeVoidAsync("attach", _root);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _disposed = true;
        ((IDisposable)this).Dispose();
        if (_interop is not null)
        {
            if (_attached)
            {
                await _interop.TryInvokeVoidAsync("detach", _root);
            }
            await _interop.DisposeAsync();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && _subscribedEditContext is not null)
        {
            _subscribedEditContext.OnValidationRequested -= OnValidationRequested;
            _subscribedEditContext = null;
        }

        base.Dispose(disposing);
    }

    private async Task OnInputChangedAsync(Picker picker, InputFileChangeEventArgs args)
    {
        if (Disabled || ReadOnly || picker != ActivePicker || args.FileCount == 0)
        {
            return;
        }

        var files = args.GetMultipleFiles(args.FileCount).ToArray();
        var errors = GetErrors(files);
        _rejectedSelection = errors.Count > 0 ? files : null;
        SetEntryErrors(errors);
        if (errors.Count > 0)
        {
            EditContext?.NotifyFieldChanged(FieldIdentifier);
            return;
        }

        // A new change on an InputFile invalidates its previous file handles.
        // Keep accepted handles readable by retaining their original element.
        PruneUnusedPickers();
        picker.Files = files;
        picker.Pending = true;
        _pickers.Insert(0, new Picker());
        try
        {
            await ProposeValueAsync(files);
            await SelectionChanged.InvokeAsync(files);
        }
        finally
        {
            picker.Pending = false;
        }
    }

    private async Task RemoveAsync(int index, IBrowserFile file)
    {
        if (Disabled || ReadOnly || index < 0 || index >= SelectedFiles.Count
            || !ReferenceEquals(SelectedFiles[index], file))
        {
            return;
        }

        var selected = SelectedFiles.Where((_, itemIndex) => itemIndex != index).ToArray();
        _rejectedSelection = null;
        SetEntryErrors(GetErrors(selected));
        await ProposeValueAsync(selected);
        await FileRemoved.InvokeAsync(file);
    }

    private async Task ClearAsync()
    {
        if (Disabled || ReadOnly || SelectedFiles.Count == 0)
        {
            return;
        }

        _rejectedSelection = null;
        var selected = Array.Empty<IBrowserFile>();
        SetEntryErrors(GetErrors(selected));
        await ProposeValueAsync(selected);
        await Cleared.InvokeAsync();
    }

    private List<string> GetErrors(IReadOnlyList<IBrowserFile> files)
    {
        var errors = new List<string>();
        if (Required && files.Count == 0)
        {
            errors.Add(string.IsNullOrWhiteSpace(RequiredValidationMessage)
                ? Localize("FileUploadRequired")
                : RequiredValidationMessage.Trim());
        }

        var countLimit = Multiple ? MaximumFileCount : 1;
        if (countLimit is int maximumCount && files.Count > maximumCount)
        {
            var template = string.IsNullOrWhiteSpace(MaximumFileCountValidationMessage)
                ? Localize("FileUploadMaximumCount", countLimit ?? 1)
                : MaximumFileCountValidationMessage.Trim();
            errors.Add(string.IsNullOrWhiteSpace(MaximumFileCountValidationMessage)
                ? template
                : ApplyLimit(template, countLimit ?? 1));
        }

        if (MaximumFileSize is long maximumFileSize
            && files.Any(file => file.Size > maximumFileSize))
        {
            var template = string.IsNullOrWhiteSpace(MaximumFileSizeValidationMessage)
                ? Localize("FileUploadMaximumFileSize", maximumFileSize)
                : MaximumFileSizeValidationMessage.Trim();
            errors.Add(string.IsNullOrWhiteSpace(MaximumFileSizeValidationMessage)
                ? template
                : ApplyLimit(template, maximumFileSize));
        }

        if (MaximumTotalSize is long maximumTotalSize && ExceedsTotalSize(files, maximumTotalSize))
        {
            var template = string.IsNullOrWhiteSpace(MaximumTotalSizeValidationMessage)
                ? Localize("FileUploadMaximumTotalSize", maximumTotalSize)
                : MaximumTotalSizeValidationMessage.Trim();
            errors.Add(string.IsNullOrWhiteSpace(MaximumTotalSizeValidationMessage)
                ? template
                : ApplyLimit(template, maximumTotalSize));
        }

        if (!string.IsNullOrWhiteSpace(Accept))
        {
            var filters = Accept.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (filters.Length > 0 && files.Any(file => !filters.Any(filter => MatchesFilter(file, filter))))
            {
                errors.Add(string.IsNullOrWhiteSpace(FileTypeValidationMessage)
                    ? UploadLocalizer["FileTypeValidation"].Value
                    : FileTypeValidationMessage.Trim());
            }
        }

        return errors;
    }

    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs args) =>
        SetEntryErrors(Disabled || ReadOnly ? [] : GetErrors(_rejectedSelection ?? SelectedFiles));

    private void PruneUnusedPickers() => _pickers.RemoveAll(picker => picker != ActivePicker
        && !picker.Pending && !picker.Files.Any(file => SelectedFiles.Any(selected => ReferenceEquals(file, selected))));

    private static bool MatchesFilter(IBrowserFile file, string filter)
    {
        if (filter.StartsWith('.'))
        {
            return file.Name.EndsWith(filter, StringComparison.OrdinalIgnoreCase);
        }

        return filter == "*/*" || (filter.EndsWith("/*", StringComparison.Ordinal)
            ? file.ContentType.StartsWith(filter[..^1], StringComparison.OrdinalIgnoreCase)
            : string.Equals(file.ContentType, filter, StringComparison.OrdinalIgnoreCase));
    }

    private static bool ExceedsTotalSize(IReadOnlyList<IBrowserFile> files, long maximumTotalSize)
    {
        long total = 0;
        foreach (var file in files)
        {
            if (file.Size > maximumTotalSize - total)
            {
                return true;
            }

            total += file.Size;
        }

        return false;
    }

    private string FormatFileDetails(IBrowserFile file) =>
        $"{FormatSize(file.Size)} - {file.ContentType}";

    private static string FormatSize(long size) =>
        size.ToString("N0", CultureInfo.CurrentCulture) + " bytes";

    private static string FormatProgressValue(double value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string FormatProgressText(double value) =>
        value.ToString("0.##", CultureInfo.CurrentCulture) + "%";

    private static string ApplyLimit(string template, long limit) =>
        template.Replace("{0}", limit.ToString(CultureInfo.CurrentCulture), StringComparison.Ordinal);

    private string GetText(string? suppliedText, string resourceKey) =>
        string.IsNullOrWhiteSpace(suppliedText) ? Localize(resourceKey) : suppliedText.Trim();

    private sealed class Picker
    {
        internal IReadOnlyList<IBrowserFile> Files { get; set; } = [];
        internal bool Pending { get; set; }
    }
}
