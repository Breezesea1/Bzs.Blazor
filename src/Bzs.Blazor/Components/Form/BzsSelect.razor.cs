using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

/// <summary>Renders a searchable, strongly typed combobox integrated with EditContext.</summary>
public sealed partial class BzsSelect<TValue> : BzsInputBase<TValue>
{
    /// <summary>Gets or sets the read-only option collection.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsSelectOption<TValue>> Options { get; set; } = [];

    /// <summary>Gets or sets the optional placeholder shown when no option is selected.</summary>
    [Parameter] public string? PlaceholderOption { get; set; }

    /// <summary>Gets or sets whether the option panel includes a search field.</summary>
    [Parameter] public bool SearchEnabled { get; set; } = true;

    /// <summary>Gets or sets the search field placeholder and accessible name.</summary>
    [Parameter] public string? SearchPlaceholder { get; set; }

    /// <summary>Gets or sets the text shown when the current search has no matches.</summary>
    [Parameter] public string? EmptyText { get; set; }

    private readonly string _instanceId = $"bzs-select-{Guid.NewGuid():N}";
    private readonly BzsOptionListState<BzsSelectOption<TValue>> _optionList;
    private string _searchText = string.Empty;
    private readonly BzsOptionTypeahead _typeahead = new();
    private bool _committing;
    private ElementReference _rootReference;
    private BzsAnchoredOverlaySession _overlaySession = default!;
    private BzsSelectInterop? _interop;
    private bool _isInteractive;
    private bool _interopInitialized;
    private int _interopInitializationAttemptCount;
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="BzsSelect{TValue}"/> class.</summary>
    public BzsSelect() => _optionList = new BzsOptionListState<BzsSelectOption<TValue>>(
        static option => option.Disabled,
        static (left, right) => EqualityComparer<TValue>.Default.Equals(left.Value, right.Value));

    private string ListboxId => $"{InputId}-listbox";
    private string SearchId => $"{InputId}-search";
    private string ConstraintId => $"{InputId}-constraint";
    private string EffectiveSearchPlaceholder => string.IsNullOrWhiteSpace(SearchPlaceholder)
        ? Localize("SelectSearchPlaceholder")
        : SearchPlaceholder.Trim();
    private string EffectiveEmptyText => string.IsNullOrWhiteSpace(EmptyText)
        ? Localize("SelectNoMatches")
        : EmptyText.Trim();
    private string? ActiveOptionId => _optionList.ActiveOption is { } active ? GetOptionId(active) : null;
    private BzsSelectOption<TValue>? SelectedOption => Options.FirstOrDefault(option => IsSelected(option.Value));
    private string SelectedText => SelectedOption?.Label
        ?? (string.IsNullOrWhiteSpace(PlaceholderOption) ? Localize("SelectPlaceholder") : PlaceholderOption.Trim());
    private string EffectiveAccessibleName => !string.IsNullOrWhiteSpace(Label) ? Label.Trim() : SelectedText;
    private IReadOnlyList<BzsSelectOption<TValue>> FilteredOptions => _optionList.Options;

    private IReadOnlyDictionary<string, object> TriggerAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-select__trigger", supportsReadOnly: false),
                StringComparer.OrdinalIgnoreCase)
            {
                ["type"] = "button",
                ["role"] = "combobox",
                ["data-bzs-anchor"] = "true",
                ["data-bzs-light"] = "action",
                ["aria-haspopup"] = "listbox",
                ["aria-expanded"] = _optionList.IsOpen ? "true" : "false",
                ["aria-controls"] = ListboxId,
                ["aria-autocomplete"] = SearchEnabled ? "list" : "none",
            };

            attributes.Remove("name");
            attributes.Remove("placeholder");
            attributes.Remove("required");
            if (ActiveOptionId is { } activeOptionId)
            {
                attributes["aria-activedescendant"] = activeOptionId;
            }
            if (string.IsNullOrWhiteSpace(Label)
                && !HasAdditionalAccessibleName(attributes))
            {
                attributes["aria-label"] = EffectiveAccessibleName;
            }

            return attributes;
        }
    }

    private IReadOnlyDictionary<string, object> NativeInputAttributes =>
        BuildInputAttributes("bzs-input bzs-select__native", supportsReadOnly: false);

    private IReadOnlyDictionary<string, object> ConstraintInputAttributes => new Dictionary<string, object>
    {
        ["id"] = ConstraintId,
        ["class"] = "bzs-select__constraint",
        ["required"] = "required",
        ["tabindex"] = "-1",
        ["aria-hidden"] = "true",
        ["data-bzs-select-constraint"] = "true",
    };

    /// <inheritdoc />
    protected override string? FormatValueAsString(TValue? value) => Options
        .FirstOrDefault(option => EqualityComparer<TValue>.Default.Equals(option.Value, value))
        ?.ValueText;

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

        var option = Options.FirstOrDefault(candidate =>
            string.Equals(candidate.ValueText, value, StringComparison.Ordinal));
        if (option is not null)
        {
            result = option.Value;
            validationErrorMessage = null;
            return true;
        }

        result = default!;
        validationErrorMessage = FormatValidationError("FormValidationSelection");
        return false;
    }

    /// <inheritdoc />
    protected override void OnInitialized() =>
        _overlaySession = new BzsAnchoredOverlaySession(JsRuntime, HandleOverlayCloseRequestedAsync, LoggerFactory);

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ValidateOptions();
        PublishOptionSnapshot();
        UpdateOverlayState();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_isInteractive)
        {
            _isInteractive = true;
            await InvokeAsync(StateHasChanged);
            return;
        }

        if (_disposed)
        {
            return;
        }

        await _overlaySession.AfterRenderAsync(_rootReference);
        if (_disposed || _interopInitialized)
        {
            return;
        }

        _interop ??= new BzsSelectInterop(JsRuntime, LoggerFactory);
        _interopInitializationAttemptCount++;
        _interopInitialized = await _interop.InitializeAsync(_instanceId, _rootReference);
        if (!_disposed
            && !_interopInitialized
            && _interopInitializationAttemptCount < BzsAnchoredOverlaySession.ImmediateAttemptLimit)
        {
            await InvokeAsync(StateHasChanged);
        }
    }

    private bool IsSelected(TValue value) => EqualityComparer<TValue>.Default.Equals(CurrentValue, value);

    private string GetOptionId(BzsSelectOption<TValue> option)
    {
        for (var index = 0; index < Options.Count; index++)
        {
            if (ReferenceEquals(Options[index], option) || Options[index].Equals(option))
            {
                return $"{InputId}-option-{index}";
            }
        }

        return $"{InputId}-option";
    }

    private string GetOptionClass(int index, bool selected, bool disabled) => string.Join(" ", new[]
    {
        "bzs-select__option",
        selected ? "bzs-select__option--selected" : null,
        index == _optionList.ActiveIndex ? "bzs-select__option--active" : null,
        disabled ? "bzs-select__option--disabled" : null,
    }.Where(static value => value is not null));

    private static bool HasAdditionalAccessibleName(IReadOnlyDictionary<string, object> attributes) =>
        attributes.ContainsKey("aria-label") || attributes.ContainsKey("aria-labelledby");

    private void Activate(int index) => _optionList.Activate(index);

    private void ToggleAsync()
    {
        if (Disabled || ReadOnly)
        {
            return;
        }

        if (_optionList.IsOpen)
        {
            _ = _overlaySession.RequestCloseAsync(false);
            return;
        }

        OpenOptionList();
    }

    private async Task SelectAsync(BzsSelectOption<TValue> option)
    {
        if (Disabled || ReadOnly || option.Disabled || _committing || !_optionList.IsOpen)
        {
            return;
        }

        _committing = true;
        try
        {
            await ProposeValueAsync(option.Value);
            if (!_disposed)
            {
                await _overlaySession.RequestCloseAsync(true);
            }
        }
        finally
        {
            _committing = false;
        }
    }

    private void OnSearchInput(ChangeEventArgs args)
    {
        _searchText = args.Value?.ToString() ?? string.Empty;
        PublishOptionSnapshot();
    }

    private void OnNativeChanged(ChangeEventArgs args)
    {
        if (!Disabled && !ReadOnly)
        {
            CurrentValueAsString = args.Value?.ToString();
        }
    }

    private async Task HandleKeyDown(KeyboardEventArgs args)
    {
        if (Disabled || ReadOnly)
        {
            return;
        }

        if (!_optionList.IsOpen && args.Key is "ArrowDown" or "ArrowUp" or " ")
        {
            OpenOptionList();
            return;
        }

        if ((!SearchEnabled || !_optionList.IsOpen) && BzsOptionTypeahead.IsPrintable(args))
        {
            if (!_optionList.IsOpen)
            {
                OpenOptionList();
            }

            _typeahead.MoveToMatch(_optionList, args.Key);
            return;
        }

        var action = _optionList.HandleKey(args.Key, commitOnSpaceWhenOpen: !SearchEnabled);
        switch (action)
        {
            case BzsOptionListAction.CommitActive when _optionList.ActiveOption is { } active:
                await SelectAsync(active);
                break;
            case BzsOptionListAction.CloseRequested:
                await _overlaySession.RequestCloseAsync(true);
                break;
        }
    }

    private void UpdateOverlayState() => _overlaySession.SetDesiredState(
        _optionList.IsOpen,
        BzsPopoverPlacement.BottomStart,
        closeOnOutsideInteraction: true,
        closeOnEscape: true);

    private Task HandleOverlayCloseRequestedAsync() => InvokeAsync(() =>
    {
        if (!_optionList.IsOpen)
        {
            return;
        }

        _optionList.Close();
        _typeahead.Reset();
        _searchText = string.Empty;
        PublishOptionSnapshot();
        UpdateOverlayState();
        StateHasChanged();
    });

    private void OpenOptionList()
    {
        _searchText = string.Empty;
        PublishOptionSnapshot();
        if (SelectedOption is { } selected)
        {
            _optionList.Open(selected);
        }
        else
        {
            _optionList.Open();
        }

        UpdateOverlayState();
    }

    private void PublishOptionSnapshot() => _optionList.SetOptions(
        BzsSelectNavigation.Filter(Options, _searchText));

    private void ValidateOptions()
    {
        if (Options is null)
        {
            throw new InvalidOperationException("BzsSelect requires an Options collection.");
        }

        var duplicate = Options.GroupBy(static option => option.ValueText, StringComparer.Ordinal)
            .FirstOrDefault(static group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"BzsSelect option ValueText '{duplicate.Key}' must be unique.");
        }

        if (Options.GroupBy(static option => option.Value, EqualityComparer<TValue>.Default)
            .Any(static group => group.Count() > 1))
        {
            throw new InvalidOperationException("BzsSelect option values must be unique.");
        }
    }

    /// <summary>Closes the option panel after a browser-owned outside or Escape interaction.</summary>
    public Task CloseFromBrowserAsync(bool restoreFocus = false) =>
        _overlaySession.CloseFromBrowserAsync(restoreFocus);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            Exception? disposalException = null;
            try
            {
                await _overlaySession.DisposeAsync();
            }
            catch (Exception exception)
            {
                disposalException = exception;
            }

            if (_interop is not null)
            {
                try
                {
                    await _interop.DisposeInstanceAsync(_instanceId);
                }
                catch (Exception exception)
                {
                    disposalException ??= exception;
                }

                try
                {
                    await _interop.DisposeAsync();
                }
                catch (Exception exception)
                {
                    disposalException ??= exception;
                }
            }

            if (disposalException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(disposalException).Throw();
            }
        }
        finally
        {
            ((IDisposable)this).Dispose();
        }
    }
}
