using System.Diagnostics.CodeAnalysis;

namespace Bzs.Blazor;

/// <summary>Renders a strongly typed segmented radio group integrated with EditContext.</summary>
/// <typeparam name="TValue">The strongly typed option value.</typeparam>
public sealed partial class BzsRadioGroup<TValue> : BzsInputBase<TValue>, IAsyncDisposable
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    private ElementReference _group;
    private BzsRadioGroupInterop? _interop;
    private bool _isInteractive;

    /// <summary>Gets or sets the read-only option collection.</summary>
    [Parameter, EditorRequired]
    public IReadOnlyList<BzsSelectOption<TValue>> Options { get; set; } = [];

    /// <summary>Gets or sets the visual treatment of the group.</summary>
    [Parameter]
    public BzsRadioGroupVariant Variant { get; set; } = BzsRadioGroupVariant.Standard;

    private string FieldLabelId => $"{InputId}-label";
    private string VariantName => Variant switch
    {
        BzsRadioGroupVariant.Standard => "standard",
        BzsRadioGroupVariant.Segmented => "segmented",
        _ => throw new ArgumentOutOfRangeException(
            nameof(Variant),
            Variant,
            "The radio group variant is not supported."),
    };
    private int FirstEnabledOptionIndex => Options.ToList().FindIndex(option => !IsOptionDisabled(option));
    private int SelectedEnabledOptionIndex => Options.ToList().FindIndex(option =>
        IsSelected(option.Value) && !IsOptionDisabled(option));
    private int LabelTargetOptionIndex => SelectedEnabledOptionIndex >= 0
        ? SelectedEnabledOptionIndex
        : FirstEnabledOptionIndex;
    private string LabelTargetId => LabelTargetOptionIndex >= 0
        ? GetOptionId(LabelTargetOptionIndex)
        : string.Empty;

    private IReadOnlyDictionary<string, object> GroupAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes(
                    $"bzs-radio-group bzs-radio-group--{VariantName}",
                    supportsReadOnly: false),
                StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = "radiogroup",
                ["data-bzs-variant"] = VariantName,
            };

            attributes.Remove("name");
            attributes.Remove("disabled");
            attributes.Remove("required");
            if (!HasAdditionalAccessibleName() && !string.IsNullOrWhiteSpace(Label))
            {
                attributes["aria-labelledby"] = FieldLabelId;
            }

            if (Disabled || ReadOnly)
            {
                attributes["aria-disabled"] = "true";
            }
            else
            {
                attributes.Remove("aria-disabled");
            }

            return attributes;
        }
    }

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

    private string GetOptionId(int index) => $"{InputId}-option-{index}";

    private bool IsSelected(TValue value) =>
        EqualityComparer<TValue>.Default.Equals(CurrentValue, value);

    private bool IsOptionDisabled(BzsSelectOption<TValue> option) =>
        Disabled || ReadOnly || option.Disabled;

    private bool IsOptionRequired(int index, BzsSelectOption<TValue> option) =>
        Required && index == FirstEnabledOptionIndex && !IsOptionDisabled(option);

    private bool HasAdditionalAccessibleName() => AdditionalAttributes?.Any(attribute =>
        (attribute.Key.Equals("aria-label", StringComparison.OrdinalIgnoreCase)
            || attribute.Key.Equals("aria-labelledby", StringComparison.OrdinalIgnoreCase))
        && !string.IsNullOrWhiteSpace(attribute.Value?.ToString())) == true;

    private async Task OnChanged(BzsSelectOption<TValue> option, ChangeEventArgs args)
    {
        if (!IsOptionDisabled(option) && !IsSelected(option.Value)
            && string.Equals(args.Value as string, option.ValueText, StringComparison.Ordinal))
        {
            await ValueChanged.InvokeAsync(option.Value);
            EditContext?.NotifyFieldChanged(FieldIdentifier);
        }
    }

    /// <inheritdoc />
    protected override Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _isInteractive = true;
            StateHasChanged();
            return Task.CompletedTask;
        }

        return (_interop ??= new BzsRadioGroupInterop(JS)).AttachAsync(_group);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        try
        {
            if (_interop is not null)
            {
                await _interop.DisposeAsync();
            }
        }
        finally
        {
            ((IDisposable)this).Dispose();
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (!Enum.IsDefined(Variant))
        {
            throw new ArgumentOutOfRangeException(
                nameof(Variant),
                Variant,
                "The radio group variant is not supported.");
        }

        if (Options is null)
        {
            throw new InvalidOperationException("BzsRadioGroup requires an Options collection.");
        }

        var duplicate = Options
            .GroupBy(static option => option.ValueText, StringComparer.Ordinal)
            .FirstOrDefault(static group => group.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"BzsRadioGroup option ValueText '{duplicate.Key}' must be unique.");
        }

        var duplicateValue = Options
            .GroupBy(static option => option.Value, EqualityComparer<TValue>.Default)
            .FirstOrDefault(static group => group.Count() > 1);
        if (duplicateValue is not null)
        {
            throw new InvalidOperationException("BzsRadioGroup option values must be unique.");
        }
    }
}
