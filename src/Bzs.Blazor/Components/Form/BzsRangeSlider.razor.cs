using System.Diagnostics.CodeAnalysis;

namespace Bzs.Blazor;

/// <summary>Edits two named slider endpoints as one controlled range.</summary>
public sealed partial class BzsRangeSlider : BzsInputBase<BzsSliderRange>
{
    /// <summary>Gets or sets the minimum value for both endpoints.</summary>
    [Parameter] public decimal Min { get; set; }

    /// <summary>Gets or sets the maximum value for both endpoints.</summary>
    [Parameter] public decimal Max { get; set; } = 100;

    /// <summary>Gets or sets the positive increment from <see cref="Min"/>.</summary>
    [Parameter] public decimal Step { get; set; } = 1;

    private BzsSliderRange? _draft;
    private BzsSliderRange _suppliedValue;
    private BzsSliderRange Displayed => _draft ?? Value;
    private BzsSliderScale Scale => new(Min, Max, Step);
    private string UpperId => $"{InputId}-upper";
    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? BzsSliderScale.Text("SliderRange") : Label;
    private string DescribedBy => string.Join(' ', new[] { Description is null ? null : DescriptionId, FieldError is null ? null : ErrorId }.OfType<string>());

    private IReadOnlyDictionary<string, object> EndpointAttributes(bool upper)
    {
        var attributes = new Dictionary<string, object>(BuildInputAttributes("bzs-range-input bzs-range-slider__input", "range", supportsReadOnly: false),
            StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = upper ? UpperId : InputId,
            ["name"] = $"{InputName}.{(upper ? nameof(BzsSliderRange.Upper) : nameof(BzsSliderRange.Lower))}",
            ["aria-valuetext"] = BzsSliderScale.Display(upper ? Displayed.Upper : Displayed.Lower),
        };
        attributes.Remove("required");
        attributes.Remove("aria-required");
        return attributes;
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        Scale.Validate();
        if (_suppliedValue != Value)
        {
            _suppliedValue = Value;
            _draft = null;
        }
        else if (_draft is { } draft && GetRangeError(draft) is null)
        {
            // A scale change made the draft valid. Only a user edit can propose it.
            _draft = null;
        }

        UpdateErrors();
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out BzsSliderRange result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        // Native forms post the named Lower and Upper controls individually.
        result = default;
        validationErrorMessage = BzsSliderScale.Text("SliderInvalid", Min, Max, Step);
        return false;
    }

    private Task ChangeLowerAsync(string? text) => ChangeEndpointAsync(text, upper: false);

    private Task ChangeUpperAsync(string? text) => ChangeEndpointAsync(text, upper: true);

    private async Task ChangeEndpointAsync(string? text, bool upper)
    {
        if (Disabled || ReadOnly)
        {
            return;
        }

        var scale = Scale;
        if (!scale.TryRead(text, out var endpoint))
        {
            SetEntryErrors([BzsSliderScale.Text("SliderInvalid", Min, Max, Step)]);
            EditContext?.NotifyFieldChanged(FieldIdentifier);
            return;
        }

        var current = Displayed;
        var proposal = upper
            ? current with { Upper = scale.Contains(current.Lower) ? Math.Max(endpoint, current.Lower) : endpoint }
            : current with { Lower = scale.Contains(current.Upper) ? Math.Min(endpoint, current.Upper) : endpoint };
        if (GetRangeError(proposal) is not null)
        {
            _draft = proposal;
            UpdateErrors();
            return;
        }

        _draft = null;
        await ProposeValueAsync(proposal);
        UpdateErrors();
    }

    private void UpdateErrors()
    {
        var error = Disabled ? null : (_draft is { } draft ? GetRangeError(draft) : null) ?? GetRangeError(Value);
        SetEntryErrors(error is null ? [] : [error]);
    }

    private string? GetRangeError(BzsSliderRange value) => value.Lower > value.Upper
        ? BzsSliderScale.Text("SliderReversed")
        : !Scale.Contains(value.Lower) || !Scale.Contains(value.Upper)
            ? BzsSliderScale.Text("SliderInvalid", Min, Max, Step)
            : null;
}
