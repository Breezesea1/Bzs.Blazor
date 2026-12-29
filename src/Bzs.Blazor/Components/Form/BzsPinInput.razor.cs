using System.Diagnostics.CodeAnalysis;
using Bzs.Blazor.Components.Form;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Edits a fixed-length ASCII digit code as one form field.</summary>
public sealed partial class BzsPinInput : BzsInputBase<string?>
{
    private string _mask = string.Empty;

    [Inject] private IStringLocalizer<BzsMaskedInputResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the number of digit positions.</summary>
    [Parameter] public int Length { get; set; } = 6;

    private string PinClass => string.IsNullOrWhiteSpace(Class) ? "bzs-pin-input" : $"bzs-pin-input {Class}";
    private string PinDescription => string.IsNullOrWhiteSpace(Description)
        ? Localizer["PinInstructions", Length].Value : Description.Trim();
    private string PinError => Localizer["IncompletePin", Length].Value;
    private string PinPlaceholder => string.IsNullOrWhiteSpace(Placeholder) ? new string('○', Length) : Placeholder;

    private IReadOnlyDictionary<string, object> PinAttributes
    {
        get
        {
            var attributes = AdditionalAttributes is null
                ? new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, object>(AdditionalAttributes, StringComparer.OrdinalIgnoreCase);
            attributes.TryAdd("autocomplete", "one-time-code");
            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(Length);
        if (_mask.Length != Length)
        {
            _mask = new string('0', Length);
        }
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out string? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = value;
        validationErrorMessage = null;
        return true;
    }
}
