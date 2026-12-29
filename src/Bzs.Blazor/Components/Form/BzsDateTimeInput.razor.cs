using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Components.Forms;

namespace Bzs.Blazor;

/// <summary>Edits the calendar date and local time of one nullable DateTime form value.</summary>
public sealed partial class BzsDateTimeInput : BzsInputBase<DateTime?>
{
    private const string NativeFormat = "yyyy-MM-dd'T'HH:mm";
    private BzsDatePairDraft<TimeOnly> _draft = default!;
    private DateTime? _suppliedValue;
    private bool _interactive;

    /// <summary>Gets or sets the culture for formatting, parsing, and field messages.</summary>
    [Parameter] public CultureInfo? Culture { get; set; }

    private IReadOnlyDictionary<string, object> NativeAttributes => BuildInputAttributes("bzs-input", "datetime-local");
    private string DescribedBy => string.Join(' ', new[] { Description is null ? null : DescriptionId, FieldError is null ? null : ErrorId }.OfType<string>());

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _draft = new(ProposePartsAsync);
        _draft.Context.OnValidationStateChanged += ChildValidationChanged;
        if (EditContext is { } editContext)
        {
            editContext.OnValidationRequested += ValidateOnSubmit;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (_suppliedValue != Value)
        {
            _suppliedValue = Value;
            RestoreSuppliedParts();
        }

        UpdateErrors();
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
    protected override string? FormatValueAsString(DateTime? value) => value?.ToString(NativeFormat, CultureInfo.InvariantCulture);

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out DateTime? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        if (DateTime.TryParseExact(value, NativeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
        {
            result = parsed;
            validationErrorMessage = null;
            return true;
        }

        result = null;
        var empty = string.IsNullOrWhiteSpace(value) && !Required;
        validationErrorMessage = empty ? null : Text("DateTimeIncomplete");
        return empty;
    }

    private Task ChangeDateAsync(DateOnly? date)
    {
        _draft.Date = date;
        return ProposePartsAsync();
    }

    private Task ChangeTimeAsync(TimeOnly? time)
    {
        _draft.Second = time;
        return ProposePartsAsync();
    }

    private async Task ProposePartsAsync()
    {
        if (Disabled || ReadOnly || !UpdateErrors())
        {
            return;
        }

        DateTime? proposal = _draft.Date is { } date && _draft.Second is { } time
            ? date.ToDateTime(time, Value?.Kind ?? DateTimeKind.Unspecified)
            : null;
        await ProposeValueAsync(proposal);
        RestoreSuppliedParts();
        UpdateErrors();
    }

    private void RestoreSuppliedParts()
    {
        _draft.Date = Value is { } dateTime ? DateOnly.FromDateTime(dateTime) : null;
        _draft.Second = Value is { } time ? TimeOnly.FromDateTime(time) : null;
    }

    private bool UpdateErrors()
    {
        if (Disabled)
        {
            SetEntryErrors([]);
            return false;
        }

        var error = _draft.Error;
        if (error is null && ((_draft.Date is null) != (_draft.Second is null) || (Required && _draft.Date is null)))
        {
            error = Text("DateTimeIncomplete");
        }

        SetEntryErrors(error is null ? [] : [error]);
        return error is null;
    }

    private void ChildValidationChanged(object? sender, ValidationStateChangedEventArgs args)
    {
        UpdateErrors();
        _ = InvokeAsync(StateHasChanged);
    }

    private void ValidateOnSubmit(object? sender, ValidationRequestedEventArgs args) => UpdateErrors();

    private string Text(string key) => BzsDateEntryResources.Get(Culture, key);

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _draft.Context.OnValidationStateChanged -= ChildValidationChanged;
            if (EditContext is { } editContext)
            {
                editContext.OnValidationRequested -= ValidateOnSubmit;
            }
        }

        base.Dispose(disposing);
    }
}
