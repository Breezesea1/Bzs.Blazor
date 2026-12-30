using System.Diagnostics.CodeAnalysis;

namespace Bzs.Blazor;

/// <summary>Edits a decimal using the browser's native slider interactions.</summary>
public sealed partial class BzsSlider : BzsInputBase<decimal>
{
    /// <summary>Gets or sets the minimum value.</summary>
    [Parameter] public decimal Min { get; set; }

    /// <summary>Gets or sets the maximum value.</summary>
    [Parameter] public decimal Max { get; set; } = 100;

    /// <summary>Gets or sets the positive increment from <see cref="Min"/>.</summary>
    [Parameter] public decimal Step { get; set; } = 1;

    private BzsSliderScale Scale => new(Min, Max, Step);
    private string NativeValue => FormatValueAsString(Value);
    private string DisplayValue => BzsSliderScale.Display(Value);
    private string InvalidValueMessage => BzsSliderScale.Text("SliderInvalid", Min, Max, Step);

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildInputAttributes("bzs-range-input bzs-slider__input", "range", supportsReadOnly: false),
                StringComparer.OrdinalIgnoreCase);
            attributes.Remove("required");
            attributes.Remove("aria-required");
            if (!Scale.Contains(Value))
            {
                attributes["aria-valuetext"] = DisplayValue;
            }

            if (string.IsNullOrWhiteSpace(Label) && !attributes.ContainsKey("aria-label") && !attributes.ContainsKey("aria-labelledby"))
            {
                attributes["aria-label"] = BzsSliderScale.Text("SliderValue");
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        Scale.Validate();
        UpdateErrors();
    }

    /// <inheritdoc />
    protected override string FormatValueAsString(decimal value) => BzsSliderScale.Native(value);

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out decimal result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        var valid = Scale.TryRead(value, out result);
        validationErrorMessage = valid ? null : InvalidValueMessage;
        return valid;
    }

    private async Task CommitAsync(string? value)
    {
        if (Disabled || ReadOnly)
        {
            return;
        }

        if (!TryParseValueFromString(value, out var parsed, out var error))
        {
            SetEntryErrors([error]);
            EditContext?.NotifyFieldChanged(FieldIdentifier);
            return;
        }

        await ProposeValueAsync(parsed);
        UpdateErrors();
    }

    private void UpdateErrors() => SetEntryErrors(Disabled || Scale.Contains(Value) ? [] : [InvalidValueMessage]);
}
