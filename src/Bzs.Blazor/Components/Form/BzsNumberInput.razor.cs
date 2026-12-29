using System.Globalization;
using System.Numerics;
using System.Diagnostics.CodeAnalysis;

namespace Bzs.Blazor;

/// <summary>Renders a generic native number input integrated with EditContext.</summary>
public sealed partial class BzsNumberInput<TValue> : BzsInputBase<TValue>
    where TValue : struct, INumber<TValue>
{
    private string? _invalidDraft;

    /// <summary>Gets or sets the native number step.</summary>
    [Parameter] public string Step { get; set; } = "any";

    private string? DisplayedValue => _invalidDraft ?? FormatValueAsString(Value);

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-number-input", "number"),
                StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(CultureInfo.CurrentCulture.Name))
            {
                attributes.TryAdd("lang", CultureInfo.CurrentCulture.Name);
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override string? FormatValueAsString(TValue value) =>
        value.ToString(null, CultureInfo.InvariantCulture);

    /// <inheritdoc />
    protected override bool TryParseValueFromString(
        string? value,
        out TValue result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        if (TValue.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result)
            || TValue.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out result))
        {
            validationErrorMessage = null;
            return true;
        }

        validationErrorMessage = FormatValidationError("FormValidationNumber");
        return false;
    }

    private Task CommitAsync(string? value)
    {
        if (Disabled || ReadOnly)
        {
            return Task.CompletedTask;
        }

        if (!TryParseValueFromString(value, out var parsed, out var error))
        {
            _invalidDraft = value ?? string.Empty;
            SetEntryErrors([error]);
            EditContext?.NotifyFieldChanged(FieldIdentifier);
            return Task.CompletedTask;
        }

        _invalidDraft = null;
        SetEntryErrors([]);
        return ProposeValueAsync(parsed);
    }
}
