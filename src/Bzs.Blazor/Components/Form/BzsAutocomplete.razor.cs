using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

/// <summary>Renders an asynchronous editable combobox integrated with EditContext.</summary>
/// <typeparam name="TValue">The selected value type.</typeparam>
public sealed partial class BzsAutocomplete<TValue> : BzsInputBase<TValue>
{
    private readonly string _instanceId = $"bzs-autocomplete-{Guid.NewGuid():N}";
    private ElementReference _rootElement;
    private BzsAnchoredOverlaySession _overlaySession = default!;
    private BzsAutocompleteInterop? _keyboardInterop;
    private BzsAutocompleteProviderAdapter<TValue>? _providerAdapter;
    private IBzsAutocompleteProvider<TValue>? _adapterProvider;
    private readonly BzsOptionListState<BzsAutocompleteOption<TValue>> _optionList = new(
        static option => option.Disabled,
        static (left, right) => ReferenceEquals(left, right));
    private BzsAutocompleteOption<TValue>? _selectedOption;
    private Exception? _providerError;
    private string _query = string.Empty;
    private string _committedQuery = string.Empty;
    private bool _loading;
    private bool _committing;
    private long? _pendingSearchClearVersion;
    private long _inputVersion;
    private bool _parametersInitialized;
    private TValue? _lastParameterValue;
    private bool _keyboardInteropInitialized;
    private int _keyboardInitializationAttemptCount;
    private bool _disposed;

    /// <summary>Gets or sets the asynchronous suggestion provider.</summary>
    [Parameter, EditorRequired]
    public IBzsAutocompleteProvider<TValue>? Provider { get; set; }

    /// <summary>Gets or sets the delay applied before a query is sent to the provider.</summary>
    [Parameter]
    public TimeSpan DebounceDelay { get; set; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Gets or sets the minimum query length required before suggestions are requested.</summary>
    [Parameter]
    public int MinimumQueryLength { get; set; } = 1;

    /// <summary>Gets or sets the template used to render a suggestion.</summary>
    [Parameter]
    public RenderFragment<BzsAutocompleteOption<TValue>>? ResultTemplate { get; set; }

    /// <summary>Gets or sets the text displayed while suggestions are loading.</summary>
    [Parameter]
    public string? LoadingText { get; set; }

    /// <summary>Gets or sets the text displayed when a query has no suggestions.</summary>
    [Parameter]
    public string? EmptyText { get; set; }

    /// <summary>Gets or sets the text displayed after a provider failure.</summary>
    [Parameter]
    public string? ErrorText { get; set; }

    /// <summary>Gets or sets the retry command text.</summary>
    [Parameter]
    public string? RetryText { get; set; }

    /// <summary>Gets or sets the clear command accessible text.</summary>
    [Parameter]
    public string? ClearText { get; set; }

    /// <summary>Gets or sets the validation message used when strict text does not match a suggestion.</summary>
    [Parameter]
    public string? SelectionValidationMessage { get; set; }

    /// <summary>Gets or sets the callback raised when the suggestion provider fails.</summary>
    [Parameter]
    public EventCallback<Exception> ProviderFailed { get; set; }

    private string ListboxId => $"{InputId}-listbox";
    private string? ActiveOptionId => _optionList.IsOpen && _optionList.ActiveIndex >= 0
        && _optionList.ActiveIndex < _optionList.Options.Count
        ? GetOptionId(_optionList.ActiveIndex)
        : null;
    private string EffectiveLoadingText => Normalize(LoadingText) ?? Localize("AutocompleteLoadingText");
    private string EffectiveEmptyText => Normalize(EmptyText) ?? Localize("AutocompleteEmptyText");
    private string EffectiveErrorText => Normalize(ErrorText) ?? Localize("AutocompleteErrorText");
    private string EffectiveRetryText => Normalize(RetryText) ?? Localize("AutocompleteRetryText");
    private string EffectiveClearText => Normalize(ClearText) ?? Localize("AutocompleteClearText");
    private string FormValueText => _selectedOption?.ValueText ?? FormatValueForForm(Value);

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-autocomplete__input", "text"),
                StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = "combobox",
                ["aria-autocomplete"] = "list",
                ["aria-haspopup"] = "listbox",
                ["aria-controls"] = ListboxId,
                ["aria-expanded"] = _optionList.IsOpen ? "true" : "false",
                ["autocomplete"] = "off",
                ["spellcheck"] = "false",
                ["data-bzs-anchor"] = "true",
            };
            attributes.Remove("name");

            if (ActiveOptionId is { } activeOptionId)
            {
                attributes["aria-activedescendant"] = activeOptionId;
            }
            else
            {
                attributes.Remove("aria-activedescendant");
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override string? FormatValueAsString(TValue? value)
    {
        if (_selectedOption is not null
            && EqualityComparer<TValue>.Default.Equals(_selectedOption.Value, value))
        {
            return _selectedOption.Label;
        }

        return value switch
        {
            null => null,
            string text => text,
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString(),
        };
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(
        string? value,
        out TValue result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        if (string.IsNullOrEmpty(value) && default(TValue) is null)
        {
            result = default!;
            validationErrorMessage = null;
            return true;
        }

        var option = _optionList.Options.FirstOrDefault(candidate => !candidate.Disabled
            && (string.Equals(candidate.Label, value, StringComparison.Ordinal)
                || string.Equals(candidate.ValueText, value, StringComparison.Ordinal)));
        if (option is not null)
        {
            result = option.Value;
            validationErrorMessage = null;
            return true;
        }

        result = default!;
        validationErrorMessage = FormatSelectionValidationMessage();
        return false;
    }

    /// <inheritdoc />
    protected override void OnInitialized() =>
        _overlaySession = new BzsAnchoredOverlaySession(JS, HandleOverlayCloseRequestedAsync, LoggerFactory);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (Provider is null)
        {
            throw new InvalidOperationException("BzsAutocomplete requires a Provider.");
        }

        if (DebounceDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(DebounceDelay), DebounceDelay, "DebounceDelay cannot be negative.");
        }

        if (MinimumQueryLength < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(MinimumQueryLength),
                MinimumQueryLength,
                "MinimumQueryLength cannot be negative.");
        }

        if (!ReferenceEquals(_adapterProvider, Provider))
        {
            _providerAdapter?.Dispose();
            _providerAdapter = new BzsAutocompleteProviderAdapter<TValue>(Provider);
            _adapterProvider = Provider;
            ResetProviderState();
            SetOpen(false);
        }

        if (!_parametersInitialized
            || !EqualityComparer<TValue>.Default.Equals(_lastParameterValue, Value))
        {
            // A binding can return the accepted clear in a later render, after
            // the input handler has already started a debounced provider call.
            var retainSearch = _pendingSearchClearVersion == _inputVersion
                && EqualityComparer<TValue>.Default.Equals(Value, default);
            _pendingSearchClearVersion = null;
            _selectedOption = retainSearch ? null : _optionList.Options.FirstOrDefault(option =>
                EqualityComparer<TValue>.Default.Equals(option.Value, Value));
            _committedQuery = FormatValueAsString(Value) ?? string.Empty;
            if (!retainSearch)
            {
                _query = _committedQuery;
                _inputVersion++;
                _providerAdapter?.Cancel();
                ResetProviderState();
                SetOpen(false);
            }
            _lastParameterValue = Value;
            _parametersInitialized = true;
        }

        if (Disabled || ReadOnly || _query.Length < MinimumQueryLength)
        {
            _providerAdapter?.Cancel();
            ResetProviderState();
            SetOpen(false);
        }

        UpdateOverlayState();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed)
        {
            return;
        }

        await _overlaySession.AfterRenderAsync(_rootElement);
        if (_disposed)
        {
            return;
        }

        if (!_keyboardInteropInitialized)
        {
            _keyboardInterop ??= new BzsAutocompleteInterop(JS, LoggerFactory);
            _keyboardInitializationAttemptCount++;
            _keyboardInteropInitialized = await _keyboardInterop.InitializeAsync(_instanceId, _rootElement);
            if (_disposed || !_keyboardInteropInitialized)
            {
                if (!_disposed && _keyboardInitializationAttemptCount < BzsAnchoredOverlaySession.ImmediateAttemptLimit)
                {
                    await InvokeAsync(StateHasChanged);
                }
                return;
            }

            _keyboardInitializationAttemptCount = 0;
        }
    }

    private async Task OnInputAsync(ChangeEventArgs args)
    {
        if (Disabled || ReadOnly || _disposed)
        {
            return;
        }

        var query = args.Value?.ToString() ?? string.Empty;
        var queryChanged = !string.Equals(_query, query, StringComparison.Ordinal);
        var version = ++_inputVersion;
        _query = query;
        if (queryChanged)
        {
            _providerAdapter?.Cancel();
            SetEntryErrors([]);
        }

        if (queryChanged && !string.Equals(_query, _committedQuery, StringComparison.Ordinal))
        {
            _pendingSearchClearVersion = EqualityComparer<TValue>.Default.Equals(Value, default) ? null : version;
            await ProposeValueAsync(default!);
            if (_disposed || version != _inputVersion)
            {
                return;
            }

            if (EqualityComparer<TValue>.Default.Equals(Value, default))
            {
                _selectedOption = null;
                _committedQuery = string.Empty;
            }

            _query = query;
        }

        if (_query.Length < MinimumQueryLength)
        {
            _providerAdapter?.Cancel();
            ResetProviderState();
            SetOpen(false);
            return;
        }

        await LoadSuggestionsAsync(bypassDebounce: false);
    }

    private async Task LoadSuggestionsAsync(bool bypassDebounce)
    {
        if (_providerAdapter is null || _disposed)
        {
            return;
        }

        _loading = true;
        _providerError = null;
        _optionList.SetOptions([]);
        SetOpen(true);
        var request = _providerAdapter.QueryAsync(_query, DebounceDelay, bypassDebounce);
        await InvokeAsync(StateHasChanged);
        var outcome = await request;
        if (_disposed || outcome is BzsCurrentProviderCallOutcome<IReadOnlyList<BzsAutocompleteOption<TValue>>>.Superseded)
        {
            return;
        }

        _loading = false;
        switch (outcome)
        {
            case BzsCurrentProviderCallOutcome<IReadOnlyList<BzsAutocompleteOption<TValue>>>.Succeeded succeeded:
                _providerError = null;
                _optionList.SetOptions(succeeded.Value);
                break;
            case BzsCurrentProviderCallOutcome<IReadOnlyList<BzsAutocompleteOption<TValue>>>.Failed failed:
                _providerError = failed.Error;
                break;
        }

        await InvokeAsync(StateHasChanged);

        if (_providerError is not null)
        {
            await ProviderFailed.InvokeAsync(_providerError);
        }
    }

    private Task RetryAsync() => Disabled || ReadOnly || _disposed
        ? Task.CompletedTask
        : LoadSuggestionsAsync(bypassDebounce: true);

    private Task ClearAsync() => AcceptAsync(null);

    private Task SelectAsync(BzsAutocompleteOption<TValue> option) => AcceptAsync(option);

    private async Task AcceptAsync(BzsAutocompleteOption<TValue>? candidate)
    {
        if (Disabled || ReadOnly || _disposed || _committing || candidate?.Disabled == true)
        {
            return;
        }

        var version = ++_inputVersion;
        _committing = true;
        _pendingSearchClearVersion = null;
        try
        {
            _providerAdapter?.Cancel();
            _loading = false;
            var proposed = candidate is null ? default! : candidate.Value;
            await ProposeValueAsync(proposed);
            if (_disposed || version != _inputVersion)
            {
                return;
            }

            if (EqualityComparer<TValue>.Default.Equals(Value, proposed))
            {
                _selectedOption = candidate;
            }

            SetEntryErrors([]);
            _lastParameterValue = Value;
            _query = FormatValueAsString(Value) ?? string.Empty;
            _committedQuery = _query;
            SetOpen(false);
            if (candidate is null)
            {
                ResetProviderState();
            }
        }
        finally
        {
            _committing = false;
        }
    }

    private Task OnBlurAsync() => Disabled || ReadOnly || _loading
        ? Task.CompletedTask
        : CommitQueryAsync();

    private async Task HandleKeyDownAsync(KeyboardEventArgs args)
    {
        if (Disabled || ReadOnly || _disposed)
        {
            return;
        }

        if (args.Key == "ArrowDown" && !_optionList.IsOpen)
        {
            if (_query.Length >= MinimumQueryLength)
            {
                await LoadSuggestionsAsync(bypassDebounce: true);
            }

            return;
        }

        if (args.Key == "Enter" && !_optionList.IsOpen)
        {
            if (!_loading)
            {
                await CommitQueryAsync();
            }

            return;
        }

        if (args.Key == "Tab")
        {
            await CommitQueryAsync();
            await CloseAsync(restoreFocus: false, cancelRequest: true);
            return;
        }

        var action = _optionList.HandleKey(args.Key);
        switch (action)
        {
            case BzsOptionListAction.CommitActive when _optionList.ActiveOption is { } active:
                await SelectAsync(active);
                break;
            case BzsOptionListAction.CommitActive when !_loading:
                await CommitQueryAsync();
                break;
            case BzsOptionListAction.CloseRequested:
                await CloseAsync(restoreFocus: true, cancelRequest: true);
                break;
        }
    }

    private Task CommitQueryAsync()
    {
        if (string.Equals(_committedQuery, _query, StringComparison.Ordinal))
        {
            return Task.CompletedTask;
        }

        if (string.IsNullOrEmpty(_query) && default(TValue) is null)
        {
            return ClearAsync();
        }

        var option = _optionList.Options.FirstOrDefault(item => !item.Disabled
            && (string.Equals(item.Label, _query, StringComparison.Ordinal)
                || string.Equals(item.ValueText, _query, StringComparison.Ordinal)));
        if (option is not null)
        {
            return SelectAsync(option);
        }

        SetEntryErrors([FormatSelectionValidationMessage()]);
        return Task.CompletedTask;
    }

    private bool IsSelected(BzsAutocompleteOption<TValue> option) =>
        EqualityComparer<TValue>.Default.Equals(CurrentValue, option.Value);

    private string GetOptionId(int index) => $"{InputId}-option-{index}";

    private string GetOptionClass(int index, BzsAutocompleteOption<TValue> option) => string.Join(" ", new[]
    {
        "bzs-autocomplete__option",
        index == _optionList.ActiveIndex ? "bzs-autocomplete__option--active" : null,
        IsSelected(option) ? "bzs-autocomplete__option--selected" : null,
        option.Disabled ? "bzs-autocomplete__option--disabled" : null,
    }.Where(static value => value is not null));

    private void Activate(int index) => _optionList.Activate(index);

    private void ResetProviderState()
    {
        _loading = false;
        _providerError = null;
        _optionList.SetOptions([]);
    }

    private void SetOpen(bool open)
    {
        if (_optionList.IsOpen == open)
        {
            return;
        }

        if (open)
        {
            _optionList.Open();
        }
        else
        {
            _optionList.Close();
        }

        UpdateOverlayState();
    }

    private Task CloseAsync(bool restoreFocus, bool cancelRequest)
    {
        if (cancelRequest)
        {
            _providerAdapter?.Cancel();
            _loading = false;
        }

        return _overlaySession.RequestCloseAsync(restoreFocus);
    }

    private void UpdateOverlayState() => _overlaySession.SetDesiredState(
        _optionList.IsOpen,
        BzsPopoverPlacement.BottomStart,
        closeOnOutsideInteraction: true,
        closeOnEscape: true);

    private string FormatSelectionValidationMessage()
    {
        var fieldName = DisplayName ?? FieldIdentifier.FieldName;
        return string.IsNullOrWhiteSpace(SelectionValidationMessage)
            ? Localize("AutocompleteSelectionValidation", fieldName)
            : SelectionValidationMessage.Trim().Replace("{0}", fieldName, StringComparison.Ordinal);
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string FormatValueForForm(TValue? value) => value switch
    {
        null => string.Empty,
        string text => text,
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture) ?? string.Empty,
        _ => value.ToString() ?? string.Empty,
    };

    /// <summary>Closes the suggestion panel after a browser-owned outside or Escape interaction.</summary>
    public Task CloseFromBrowserAsync(bool restoreFocus = false) =>
        _overlaySession.CloseFromBrowserAsync(restoreFocus);

    private Task HandleOverlayCloseRequestedAsync()
    {
        if (_disposed || !_optionList.IsOpen)
        {
            return Task.CompletedTask;
        }

        return InvokeAsync(() =>
        {
            if (!_disposed && _optionList.IsOpen)
            {
                _providerAdapter?.Cancel();
                _loading = false;
                SetOpen(false);
                StateHasChanged();
            }
        });
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _providerAdapter?.Dispose();
        _providerAdapter = null;

        Exception? disposalException = null;
        try
        {
            try
            {
                await _overlaySession.DisposeAsync();
            }
            catch (Exception exception)
            {
                disposalException = exception;
            }

            if (_keyboardInterop is not null)
            {
                try
                {
                    await _keyboardInterop.DisposeInstanceAsync(_instanceId);
                }
                catch (Exception exception)
                {
                    disposalException ??= exception;
                }

                try
                {
                    await _keyboardInterop.DisposeAsync();
                }
                catch (Exception exception)
                {
                    disposalException ??= exception;
                }
            }
        }
        finally
        {
            ((IDisposable)this).Dispose();
        }

        if (disposalException is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(disposalException).Throw();
        }
    }
}
