using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Edits or displays a nullable, whole-star rating and integrates with EditContext.</summary>
public sealed partial class BzsRating : BzsInputBase<int?>, IAsyncDisposable
{
    private static readonly BzsIconData Star = new("m12 2 3 6.3 7 1-5 4.9 1.2 7-6.2-3.3-6.2 3.3 1.2-7-5-4.9 7-1L12 2Z");

    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private IStringLocalizer<BzsRatingResources> Text { get; set; } = default!;

    private ElementReference _group;
    private BzsRadioGroupInterop? _interop;

    /// <summary>Gets or sets the number of stars. The default is five.</summary>
    [Parameter] public int Maximum { get; set; } = 5;

    /// <summary>Gets or sets the clear command label. When omitted, the label is localized.</summary>
    [Parameter] public string? ClearText { get; set; }

    private string FieldLabelId => $"{InputId}-label";
    private string ValueTextId => $"{InputId}-value";
    private string LabelTargetId => ReadOnly ? string.Empty : GetOptionId(Value ?? 1);
    private string ValueText => Value is int value ? ValueLabel(value) : Text["Unset"].Value;
    private string EffectiveClearText => string.IsNullOrWhiteSpace(ClearText) ? Text["Clear"].Value : ClearText.Trim();

    private IReadOnlyDictionary<string, object> GroupAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-rating", supportsReadOnly: false), StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = ReadOnly ? "group" : "radiogroup",
            };
            attributes.Remove("disabled");
            attributes.Remove("readonly");
            attributes.Remove("aria-readonly");
            attributes.Remove("name");
            attributes.Remove("placeholder");
            attributes.Remove("required");
            if (ReadOnly || Disabled)
            {
                attributes.Remove("aria-required");
                attributes["aria-describedby"] = attributes.TryGetValue("aria-describedby", out var description)
                    ? $"{description} {ValueTextId}"
                    : ValueTextId;
            }

            if (Disabled)
            {
                attributes["aria-disabled"] = "true";
            }

            if (!attributes.ContainsKey("aria-label") && !attributes.ContainsKey("aria-labelledby"))
            {
                if (string.IsNullOrWhiteSpace(Label))
                {
                    attributes["aria-label"] = Text["Label"].Value;
                }
                else
                {
                    attributes["aria-labelledby"] = FieldLabelId;
                }
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Maximum);
        if (Value is int value && (value < 1 || value > Maximum))
        {
            throw new ArgumentOutOfRangeException(nameof(Value), value, "A rating must be between one and Maximum, or null.");
        }
    }

    /// <inheritdoc />
    protected override Task OnAfterRenderAsync(bool firstRender) => ReadOnly || Disabled
        ? Task.CompletedTask
        : (_interop ??= new BzsRadioGroupInterop(JS)).AttachAsync(_group);

    /// <inheritdoc />
    protected override string? FormatValueAsString(int? value) => value?.ToString(CultureInfo.InvariantCulture);

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out int? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed)
            && parsed > 0 && parsed <= Maximum)
        {
            result = parsed;
            validationErrorMessage = null;
            return true;
        }

        result = null;
        validationErrorMessage = FormatValidationError("FormValidationSelection");
        return false;
    }

    private string GetOptionId(int rating) => $"{InputId}-option-{rating}";
    private string ValueLabel(int rating) => Text["Value", rating, Maximum].Value;
    private Task ClearAsync() => RequestChangeAsync(null);

    private async Task RequestChangeAsync(int? rating)
    {
        if (!ReadOnly && !Disabled && rating != Value)
        {
            await ValueChanged.InvokeAsync(rating);
            EditContext?.NotifyFieldChanged(FieldIdentifier);
        }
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
}
