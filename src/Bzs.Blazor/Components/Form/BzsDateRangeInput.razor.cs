using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using Microsoft.AspNetCore.Components.Forms;

namespace Bzs.Blazor;

/// <summary>Edits two inclusive calendar endpoints as one controlled form value.</summary>
public sealed partial class BzsDateRangeInput : BzsInputBase<BzsDateRange?>
{
    private BzsDatePairDraft<DateOnly> _draft = default!;
    private BzsDateRange? _suppliedValue;
    private (DateOnly? Min, DateOnly? Max, bool Required) _constraints;

    /// <summary>Gets or sets the culture for formatting, parsing, and field messages.</summary>
    [Parameter] public CultureInfo? Culture { get; set; }

    /// <summary>Gets or sets the earliest date allowed for either endpoint.</summary>
    [Parameter] public DateOnly? Min { get; set; }

    /// <summary>Gets or sets the latest date allowed for either endpoint.</summary>
    [Parameter] public DateOnly? Max { get; set; }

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
        var constraints = (Min, Max, Required);
        if (_suppliedValue != Value)
        {
            _suppliedValue = Value;
            RestoreSuppliedParts();
        }
        else if (_constraints != constraints && GetDraftError() is null)
        {
            // A constraint change can make a draft valid without a user edit.
            RestoreSuppliedParts();
        }

        _constraints = constraints;
        UpdateErrors();
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out BzsDateRange? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        // Native forms post the named Start and End controls individually.
        result = null;
        validationErrorMessage = Text("RangeIncomplete");
        return false;
    }

    private Task ChangeStartAsync(DateOnly? start)
    {
        _draft.Date = start;
        return ProposePartsAsync();
    }

    private Task ChangeEndAsync(DateOnly? end)
    {
        _draft.Second = end;
        return ProposePartsAsync();
    }

    private async Task ProposePartsAsync()
    {
        if (Disabled || ReadOnly)
        {
            return;
        }

        var error = GetDraftError();
        if (error is not null)
        {
            SetEntryErrors([error]);
            return;
        }

        BzsDateRange? proposal = _draft.Date is { } start && _draft.Second is { } end
            ? new(start, end)
            : null;
        await ProposeValueAsync(proposal);
        RestoreSuppliedParts();
        UpdateErrors();
    }

    private void RestoreSuppliedParts()
    {
        _draft.Date = Value?.Start;
        _draft.Second = Value?.End;
    }

    private void UpdateErrors()
    {
        var error = Disabled ? null : GetDraftError() ?? GetRangeError(Value?.Start, Value?.End);
        SetEntryErrors(error is null ? [] : [error]);
    }

    private string? GetDraftError() => _draft.Error ?? GetRangeError(_draft.Date, _draft.Second);

    private string? GetRangeError(DateOnly? start, DateOnly? end)
    {
        if ((start is null) != (end is null) || (Required && start is null))
        {
            return Text("RangeIncomplete");
        }

        if (start > end)
        {
            return Text("RangeReversed");
        }

        return start < Min || end > Max ? Text("RangeOutOfBounds") : null;
    }

    private void ChildValidationChanged(object? sender, ValidationStateChangedEventArgs args)
    {
        UpdateErrors();
        _ = InvokeAsync(StateHasChanged);
    }

    private void ValidateOnSubmit(object? sender, ValidationRequestedEventArgs args) => UpdateErrors();

    private string Text(string key) => BzsDateEntryResources.Get(Culture, key);

    private string FormatDate(DateOnly date) => date.ToString("d",
        BzsDateCalendarMath.CreateGregorianCulture(Culture ?? CultureInfo.CurrentCulture));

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
