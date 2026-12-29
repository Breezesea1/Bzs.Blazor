using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

/// <summary>Accepts a nullable local time using the culture's short time format and minute precision.</summary>
public sealed partial class BzsTimeInput : BzsInputBase<TimeOnly?>
{
    private const string NativeFormat = "HH:mm";
    private bool _interactive;
    private bool _invalidDraft;
    private string? _draft;
    private TimeOnly? _suppliedValue;

    /// <summary>Gets or sets the culture for formatting, parsing, and field messages.</summary>
    [Parameter] public CultureInfo? Culture { get; set; }

    private CultureInfo EffectiveCulture => Culture ?? CultureInfo.CurrentCulture;
    private string? NativeValue => Value?.ToString(NativeFormat, CultureInfo.InvariantCulture);
    private string? DisplayedValue => _draft ?? FormatValueAsString(Value);
    private string InvalidTimeMessage => BzsDateEntryResources.Get(Culture, "TimeInvalid", DisplayName ?? Label ?? FieldIdentifier.FieldName);

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-time-input", _interactive ? "text" : "time"),
                StringComparer.OrdinalIgnoreCase);
            if (Culture is not null)
            {
                attributes["lang"] = Culture.Name;
                attributes["dir"] = Culture.TextInfo.IsRightToLeft ? "rtl" : "ltr";
            }
            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (_suppliedValue != Value)
        {
            _suppliedValue = Value;
            ResetDraft();
        }

        SetEntryErrors(Disabled || !_invalidDraft ? [] : [InvalidTimeMessage]);
    }

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _interactive = true;
            StateHasChanged();
        }
    }

    /// <inheritdoc />
    protected override string? FormatValueAsString(TimeOnly? value) => value?.ToString("t", EffectiveCulture);

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out TimeOnly? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = null;
        validationErrorMessage = null;
        if (string.IsNullOrWhiteSpace(value) && !Required)
        {
            return true;
        }

        if (TimeOnly.TryParseExact(value, "t", EffectiveCulture, DateTimeStyles.AllowWhiteSpaces, out var time)
            || TimeOnly.TryParseExact(value, NativeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time))
        {
            result = new TimeOnly(time.Hour, time.Minute);
            return true;
        }

        validationErrorMessage = InvalidTimeMessage;
        return false;
    }

    private void SetDraft(string? value)
    {
        if (!Disabled && !ReadOnly)
        {
            _draft = value;
        }
    }

    private async Task CommitChangedAsync(ChangeEventArgs args)
    {
        if (Disabled || ReadOnly)
        {
            return;
        }

        var text = args.Value?.ToString();
        if (!TryParseValueFromString(text, out var result, out var error))
        {
            _draft = text ?? string.Empty;
            _invalidDraft = true;
            SetEntryErrors([error]);
            EditContext?.NotifyFieldChanged(FieldIdentifier);
            return;
        }

        if (result != Value)
        {
            ResetDraft();
            await ProposeValueAsync(result);
        }
        else
        {
            await RecoverDraftAsync();
        }
    }

    private Task CancelOnEscape(KeyboardEventArgs args) => args.Key == "Escape" && !Disabled && !ReadOnly
        ? RecoverDraftAsync()
        : Task.CompletedTask;

    private Task RecoverDraftAsync()
    {
        var recovered = _invalidDraft;
        ResetDraft();
        return recovered && EditContext?.Model is IBzsDatePairDraft pair ? pair.RecoverAsync() : Task.CompletedTask;
    }

    private void ResetDraft()
    {
        _draft = null;
        _invalidDraft = false;
        SetEntryErrors([]);
    }
}
