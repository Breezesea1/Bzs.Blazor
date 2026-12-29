using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Resources;
using Microsoft.AspNetCore.Components.Forms;

namespace Bzs.Blazor;

/// <summary>Edits an sRGB colour using named swatches, channel sliders, and hexadecimal entry.</summary>
public sealed partial class BzsColorPicker : BzsInputBase<string?>
{
    private static readonly ResourceManager Resources = new(
        "Bzs.Blazor.Localization.BzsColorPickerResources", typeof(BzsColorPicker).Assembly);
    private readonly Channels _channels = new();
    private EditContext _draftContext = default!;
    private BzsAnchoredOverlaySession _overlay = default!;
    private ElementReference _root;
    private bool _interactive;
    private bool _open;
    private bool _committing;
    private bool _disposed;
    private bool _validateRequired;
    private string _draft = string.Empty;

    /// <summary>Gets or sets the optional list of named colours. An empty list uses the built-in palette.</summary>
    [Parameter] public IReadOnlyList<BzsColorSwatch> Swatches { get; set; } = [];

    private string PanelId => $"{InputId}-palette";
    private string HexId => $"{InputId}-hex";
    private string ValueId => $"{InputId}-value";
    private string? AcceptedColor => Normalize(Value);
    private string? DraftColor => Normalize(_draft);
    private string? DraftError => DraftColor is null ? Text("ColorInvalid") : null;
    private IReadOnlyDictionary<string, object> NativeAttributes => BuildInputAttributes("bzs-input", "text");

    private IReadOnlyList<BzsColorSwatch> AvailableSwatches => Swatches.Count > 0 ? Swatches :
    [
        new(Text("ColorRed"), "#CB3448"),
        new(Text("ColorGreen"), "#24814E"),
        new(Text("ColorBlue"), "#2864C8"),
        new(Text("ColorBlack"), "#000000"),
        new(Text("ColorWhite"), "#FFFFFF"),
    ];

    private IReadOnlyDictionary<string, object> TriggerAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-color-picker__trigger", "button", supportsReadOnly: false),
                StringComparer.OrdinalIgnoreCase)
            {
                ["aria-haspopup"] = "dialog",
                ["aria-expanded"] = _open ? "true" : "false",
                ["aria-controls"] = PanelId,
                ["data-bzs-anchor"] = "true",
            };
            attributes.Remove("name");
            attributes.Remove("required");
            attributes.Remove("aria-required");
            if (AcceptedColor is not null)
            {
                attributes["aria-describedby"] = attributes.TryGetValue("aria-describedby", out var descriptions)
                    ? $"{descriptions} {ValueId}"
                    : ValueId;
            }
            if (string.IsNullOrWhiteSpace(Label) && !attributes.ContainsKey("aria-label") && !attributes.ContainsKey("aria-labelledby"))
            {
                attributes["aria-label"] = Text("ColorChoose");
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _overlay = new BzsAnchoredOverlaySession(JsRuntime, OnCloseAsync, LoggerFactory);
        if (EditContext is { } editContext)
        {
            editContext.OnValidationRequested += ValidateOnSubmit;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        foreach (var swatch in Swatches)
        {
            if (string.IsNullOrWhiteSpace(swatch.Label) || Normalize(swatch.Value) is null)
            {
                throw new InvalidOperationException($"{nameof(Swatches)} requires named colours in #RRGGBB notation.");
            }
        }

        ValidateAccepted();
        if (_open && (Disabled || ReadOnly))
        {
            _open = false;
            _draft = string.Empty;
        }
        UpdateOverlay();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _interactive = true;
            await InvokeAsync(StateHasChanged);
            return;
        }

        await _overlay.AfterRenderAsync(_root);
    }

    /// <inheritdoc />
    protected override string? FormatValueAsString(string? value) => Normalize(value);

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out string? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = Normalize(value);
        var valid = result is not null || (!Required && string.IsNullOrWhiteSpace(value));
        validationErrorMessage = valid ? null : Text("ColorInvalid");
        return valid;
    }

    private Task ToggleAsync()
    {
        if (Disabled || ReadOnly || _committing)
        {
            return Task.CompletedTask;
        }

        if (_open)
        {
            return CancelAsync();
        }

        _draftContext = new EditContext(_channels);
        SetDraft(AcceptedColor ?? "#000000");
        _open = true;
        UpdateOverlay();
        return Task.CompletedTask;
    }

    private void SetDraft(string? text)
    {
        _draft = text ?? string.Empty;
        if (Normalize(text) is { } normalized)
        {
            _channels.Red = byte.Parse(normalized.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            _channels.Green = byte.Parse(normalized.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            _channels.Blue = byte.Parse(normalized.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
    }

    private void SetRed(decimal value)
    {
        _channels.Red = value;
        UpdateHexFromChannels();
    }

    private void SetGreen(decimal value)
    {
        _channels.Green = value;
        UpdateHexFromChannels();
    }

    private void SetBlue(decimal value)
    {
        _channels.Blue = value;
        UpdateHexFromChannels();
    }

    private void UpdateHexFromChannels() => _draft =
        $"#{(byte)_channels.Red:X2}{(byte)_channels.Green:X2}{(byte)_channels.Blue:X2}";

    private async Task ApplyAsync()
    {
        if (Disabled || ReadOnly || !_open || _committing || DraftColor is not { } color)
        {
            return;
        }

        _committing = true;
        try
        {
            if (!string.Equals(AcceptedColor, color, StringComparison.Ordinal))
            {
                await ProposeValueAsync(color);
            }
            ValidateAccepted(requireValue: true);
            await _overlay.RequestCloseAsync(restoreFocus: true);
        }
        finally
        {
            _committing = false;
        }
    }

    private Task CancelAsync() => _overlay.RequestCloseAsync(restoreFocus: true);

    private Task OnCloseAsync() => InvokeAsync(() =>
    {
        if (_disposed || !_open)
        {
            return;
        }
        CloseState();
        StateHasChanged();
    });

    private void CloseState()
    {
        _open = false;
        _draft = string.Empty;
        UpdateOverlay();
    }

    private void UpdateOverlay() => _overlay.SetDesiredState(_open, BzsPopoverPlacement.BottomStart,
        closeOnOutsideInteraction: true, closeOnEscape: true, restoreFocusOnBrowserClose: true);

    private void ValidateOnSubmit(object? sender, ValidationRequestedEventArgs args) => ValidateAccepted(requireValue: true);

    private void ValidateAccepted(bool requireValue = false)
    {
        _validateRequired |= requireValue;
        var invalid = !Disabled && AcceptedColor is null
            && (!string.IsNullOrWhiteSpace(Value) || (_validateRequired && Required));
        SetEntryErrors(invalid ? [Text("ColorInvalid")] : []);
    }

    private static string? Normalize(string? text)
    {
        var value = text?.Trim();
        if (value is not { Length: 7 } || value[0] != '#')
        {
            return null;
        }
        foreach (var character in value.AsSpan(1))
        {
            if (!char.IsAsciiHexDigit(character))
            {
                return null;
            }
        }
        return value.ToUpperInvariant();
    }

    private static string Text(string key, params object[] arguments)
    {
        var pattern = Resources.GetString(key, CultureInfo.CurrentUICulture) ?? key;
        return arguments.Length == 0 ? pattern : string.Format(CultureInfo.CurrentCulture, pattern, arguments);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        try
        {
            await _overlay.DisposeAsync();
        }
        finally
        {
            ((IDisposable)this).Dispose();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && EditContext is { } editContext)
        {
            editContext.OnValidationRequested -= ValidateOnSubmit;
        }
        base.Dispose(disposing);
    }

    private sealed class Channels
    {
        public decimal Red { get; set; }
        public decimal Green { get; set; }
        public decimal Blue { get; set; }
    }
}
