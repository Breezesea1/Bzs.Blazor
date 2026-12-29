using System.Diagnostics.CodeAnalysis;

namespace Bzs.Blazor;

/// <summary>Renders a native text input integrated with EditContext.</summary>
public sealed partial class BzsTextInput : BzsInputBase<string?>
{
    private bool _isComposing;
    private string? _compositionValue;
    private string? _trailingCompositionValue;

    /// <summary>Gets or sets the constrained native text-family type.</summary>
    [Parameter] public BzsTextInputType InputType { get; set; } = BzsTextInputType.Text;

    /// <summary>Gets or sets when native changes commit the input value.</summary>
    [Parameter] public BzsInputUpdateMode UpdateMode { get; set; } = BzsInputUpdateMode.Change;

    private string? DisplayedValue => _isComposing ? _compositionValue : Value;

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-text-input", GetNativeInputType()),
                StringComparer.OrdinalIgnoreCase);
            attributes.Remove("oninput");
            attributes.Remove("oncompositionstart");
            attributes.Remove("oncompositionend");
            attributes.Remove("onbzscompositionend");
            if (UpdateMode == BzsInputUpdateMode.Input)
            {
                attributes["oncompositionstart"] = EventCallback.Factory.Create<EventArgs>(
                    this,
                    OnCompositionStarted);
                attributes["onbzscompositionend"] = EventCallback.Factory.Create<ChangeEventArgs>(
                    this,
                    OnCompositionEnded);
            }
            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (!Enum.IsDefined(InputType))
        {
            throw new ArgumentOutOfRangeException(
                nameof(InputType),
                InputType,
                "The text input type is not supported.");
        }

        if (!Enum.IsDefined(UpdateMode))
        {
            throw new ArgumentOutOfRangeException(
                nameof(UpdateMode),
                UpdateMode,
                "The text input update mode is not supported.");
        }
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(
        string? value,
        out string? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = value;
        validationErrorMessage = null;
        return true;
    }

    private Task OnInputAsync(string? value)
    {
        if (_isComposing)
        {
            _compositionValue = value;
            return Task.CompletedTask;
        }

        if (_trailingCompositionValue is not null
            && string.Equals(_trailingCompositionValue, value, StringComparison.Ordinal))
        {
            _trailingCompositionValue = null;
            return Task.CompletedTask;
        }

        _trailingCompositionValue = null;
        return CommitAsync(value);
    }

    private void OnCompositionStarted(EventArgs _)
    {
        _isComposing = !Disabled && !ReadOnly;
        _compositionValue = Value;
        _trailingCompositionValue = null;
    }

    private Task OnCompositionEnded(ChangeEventArgs args)
    {
        _isComposing = false;
        var value = args.Value?.ToString();
        _trailingCompositionValue = value;
        return CommitAsync(value);
    }

    private Task CommitAsync(string? value) =>
        Disabled || ReadOnly ? Task.CompletedTask : ProposeValueAsync(value);

    private string GetNativeInputType() => InputType switch
    {
        BzsTextInputType.Email => "email",
        BzsTextInputType.Search => "search",
        _ => "text",
    };
}
