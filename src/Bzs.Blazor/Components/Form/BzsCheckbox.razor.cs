using System.Diagnostics.CodeAnalysis;

namespace Bzs.Blazor;

/// <summary>Renders a native checkbox integrated with EditContext.</summary>
public sealed partial class BzsCheckbox : BzsInputBase<bool>
{
    private bool _isInteractive;
    private long _changeRevision;

    private IReadOnlyDictionary<string, object> InputAttributes =>
        BuildInputAttributes("bzs-input bzs-checkbox", supportsReadOnly: false);

    /// <inheritdoc />
    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            _isInteractive = true;
            StateHasChanged();
        }
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(
        string? value,
        out bool result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        if (bool.TryParse(value, out result))
        {
            validationErrorMessage = null;
            return true;
        }

        validationErrorMessage = FormatValidationError("FormValidationBoolean");
        return false;
    }

    private async Task RequestChangeAsync(bool value)
    {
        // Acknowledge every native change, including a declined or repeated value.
        _changeRevision++;
        if (!Disabled && !ReadOnly && value != Value)
        {
            await ValueChanged.InvokeAsync(value);
            EditContext?.NotifyFieldChanged(FieldIdentifier);
        }
    }
}
