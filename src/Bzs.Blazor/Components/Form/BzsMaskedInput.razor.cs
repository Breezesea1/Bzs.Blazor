using System.Diagnostics.CodeAnalysis;
using Bzs.Blazor.Components.Form;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Bzs.Blazor;

/// <summary>Edits an unformatted value through a pattern of slots and separators.</summary>
public sealed partial class BzsMaskedInput : BzsInputBase<string?>, IAsyncDisposable
{
    private const string ModulePath = "./_content/Bzs.Blazor/Components/Form/BzsMaskedInput.razor.js";
    private BzsMaskedInputPattern _pattern = default!;
    private string? _compiledMask;
    private ElementReference _input;
    private BzsJsModule? _interop;
    private DotNetObjectReference<BrowserEdits>? _browserEdits;
    private string[]? _attachedTokens;
    private string[]? _attachingTokens;
    private string? _markupValue;
    private int _maskGeneration;
    private int _latestEdit;
    private int _settledEdit;
    private EditContext? _subscribedEditContext;
    private bool _validate;
    private bool _disposed;

    [Inject] private IJSRuntime JsRuntime { get; set; } = default!;
    [Inject] private ILoggerFactory? LoggerFactory { get; set; }
    [Inject] private IStringLocalizer<BzsMaskedInputResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the mask. Use <c>0</c> for a digit, <c>A</c> for a letter,
    /// <c>*</c> for either, and backslash to escape a literal.</summary>
    [Parameter, EditorRequired] public string Mask { get; set; } = "";

    /// <summary>Gets or sets the validation message for an incomplete value.</summary>
    [Parameter] public string? IncompleteValidationMessage { get; set; }

    private string DisplayedValue => _pattern.Format(Value ?? string.Empty);
    // Once attached, updates flow through BrowserState so Blazor never rewrites a live draft.
    private string MarkupValue => _markupValue ?? DisplayedValue;
    private string BrowserState => FormattableString.Invariant($"{_maskGeneration}:{_settledEdit}:{Value}");
    private EventCallback<ChangeEventArgs> FallbackInput => _attachedTokens is null
        ? EventCallback.Factory.Create<ChangeEventArgs>(this, OnFallbackInputAsync)
        : default;
    private string Instructions => string.IsNullOrWhiteSpace(Description)
        ? Localizer["MaskInstructions", Mask].Value : Description.Trim();

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-masked-input", "text"), StringComparer.OrdinalIgnoreCase);
            attributes.TryAdd("inputmode", _pattern.IsNumeric ? "numeric" : "text");
            var describedBy = attributes.GetValueOrDefault("aria-describedby")?.ToString();
            if (string.IsNullOrWhiteSpace(describedBy))
            {
                attributes["aria-describedby"] = DescriptionId;
            }
            else if (!describedBy.Split(' ', StringSplitOptions.RemoveEmptyEntries).Contains(DescriptionId))
            {
                attributes["aria-describedby"] = $"{DescriptionId} {describedBy}";
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (_pattern is null || !string.Equals(_compiledMask, Mask, StringComparison.Ordinal))
        {
            _pattern = new BzsMaskedInputPattern(Mask);
            _compiledMask = Mask;
            _maskGeneration++;
            _latestEdit = 0;
            _settledEdit = 0;
        }

        if (EditContext is not null && _subscribedEditContext is null)
        {
            _subscribedEditContext = EditContext;
            _subscribedEditContext.OnValidationRequested += OnValidationRequested;
        }

        if (_validate)
        {
            Validate();
        }
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out string? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = _pattern.Read(value ?? string.Empty);
        validationErrorMessage = null;
        return true;
    }

    private Task OnFallbackInputAsync(ChangeEventArgs args) => _attachedTokens is null && _latestEdit == 0
        ? CommitAsync(args.Value as string)
        : Task.CompletedTask;

    private async Task CommitAsync(string? value)
    {
        if (_disposed || Disabled || ReadOnly)
        {
            return;
        }

        TryParseValueFromString(value, out var raw, out _);
        _validate = true;
        await ProposeValueAsync(raw);
        Validate();
    }

    private void OnValidationRequested(object? sender, ValidationRequestedEventArgs args)
    {
        _validate = true;
        Validate();
    }

    private void Validate()
    {
        var hasValue = !string.IsNullOrEmpty(Value);
        var error = !Disabled && (hasValue || Required) && !_pattern.IsComplete(Value ?? string.Empty);
        SetEntryErrors(error
            ? [string.IsNullOrWhiteSpace(IncompleteValidationMessage)
                ? Localizer["IncompleteMask"].Value : IncompleteValidationMessage.Trim()]
            : []);
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        var tokens = _pattern.Tokens;
        if (_disposed || _attachedTokens == tokens || _attachingTokens == tokens)
        {
            return;
        }

        _attachingTokens = tokens;
        _markupValue ??= DisplayedValue;
        _browserEdits ??= DotNetObjectReference.Create(new BrowserEdits(this));
        _interop ??= new BzsJsModule(JsRuntime, ModulePath, LoggerFactory,
            new BzsJsModuleOptions(TreatInvalidOperationDuringImportAsTransient: true));
        var attached = await _interop.TryInvokeAsync<bool>("attach", _input, tokens, _maskGeneration, _browserEdits);
        if (_disposed || _attachingTokens != tokens)
        {
            return;
        }

        _attachingTokens = null;
        if (attached.Succeeded && attached.Result)
        {
            _attachedTokens = tokens;
            StateHasChanged();
        }
        else if (_attachedTokens is null)
        {
            _markupValue = null;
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

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        // Blazor prefers IAsyncDisposable when both disposal contracts are present.
        ((IDisposable)this).Dispose();
        try
        {
            if (_interop is not null)
            {
                if (_interop.IsLoaded)
                {
                    await _interop.TryInvokeVoidAsync("detach", _input);
                }

                await _interop.DisposeAsync();
            }
        }
        finally
        {
            _browserEdits?.Dispose();
        }
    }

    private sealed class BrowserEdits(BzsMaskedInput owner)
    {
        [JSInvokable]
        public Task CommitAsync(int generation, int edit, string value) => owner.InvokeAsync(async () =>
        {
            if (owner._disposed || generation != owner._maskGeneration || edit <= owner._latestEdit)
            {
                return;
            }

            owner._latestEdit = edit;
            await owner.CommitAsync(value);
            if (!owner._disposed && generation == owner._maskGeneration && edit == owner._latestEdit)
            {
                owner._settledEdit = edit;
                owner.StateHasChanged();
            }
        });
    }
}
