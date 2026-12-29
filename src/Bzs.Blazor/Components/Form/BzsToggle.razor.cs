using System.Diagnostics.CodeAnalysis;

namespace Bzs.Blazor;

/// <summary>Renders a compact switch backed by a native checkbox and integrated with EditContext.</summary>
public sealed partial class BzsToggle : BzsInputBase<bool>
{
    private bool _isInteractive;
    private long _changeRevision;

    /// <summary>Gets or sets optional text displayed inside the switch when enabled.</summary>
    [Parameter]
    public string? OnText { get; set; }

    /// <summary>Gets or sets optional text displayed inside the switch when disabled.</summary>
    [Parameter]
    public string? OffText { get; set; }

    private static string? NormalizeText(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-toggle__input", supportsReadOnly: false),
                StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = "switch",
            };

            return attributes;
        }
    }

    private static IReadOnlyDictionary<string, object> GetTrackAttributes(IReadOnlyDictionary<string, object> inputAttributes) =>
        inputAttributes.Where(static attribute => attribute.Key is
                "data-bzs-size" or "data-bzs-shape" or "data-bzs-material" or "data-bzs-density")
            .ToDictionary();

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
