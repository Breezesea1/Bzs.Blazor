using System.Diagnostics.CodeAnalysis;
using Bzs.Blazor.Localization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Edits an ordered set of free-text tags with optional local suggestions.</summary>
public sealed partial class BzsTagInput
{
    private static readonly StringComparer TagComparer = StringComparer.OrdinalIgnoreCase;
    private static readonly char[] Separators = [',', '\r', '\n'];
    private readonly BzsOptionListState<string> _options = new(_ => false, TagComparer.Equals);
    private BzsAnchoredOverlaySession _overlay = default!;
    private BzsJsModule _module = default!;
    private DotNetObjectReference<PasteHandler>? _pasteReference;
    private ElementReference _root;
    private ElementReference _entry;
    private string[] _tags = [];
    private string[]? _pendingAddition;
    private string _draft = string.Empty;
    private bool _browsing;
    private bool _validate;
    private bool _proposing;
    private bool _connected;
    private bool _disposed;
    private int _revealedIndex = -1;

    [Inject] private IStringLocalizer<CollectionResources> Text { get; set; } = default!;

    /// <summary>Gets or sets optional suggestions. Tags are trimmed and compared ordinally, ignoring case.</summary>
    [Parameter] public IReadOnlyList<string> Suggestions { get; set; } = [];

    private bool Editable => !Disabled && !ReadOnly;
    private int ActiveIndex => _browsing ? _options.ActiveIndex : -1;
    private string OptionsId => $"{InputId}-suggestions";
    private string OptionId(int index) => $"{OptionsId}-{index}";

    private IReadOnlyDictionary<string, object> InputAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildInputAttributes("bzs-input bzs-tag-input__entry", "text"))
            {
                ["role"] = "combobox",
                ["autocomplete"] = "off",
                ["data-bzs-anchor"] = "true",
                ["aria-autocomplete"] = "list",
                ["aria-expanded"] = _options.IsOpen ? "true" : "false",
            };
            attributes.Remove("name");
            attributes.Remove("required");
            if (_options.IsOpen)
            {
                attributes["aria-controls"] = OptionsId;
            }
            if (ActiveIndex >= 0)
            {
                attributes["aria-activedescendant"] = OptionId(ActiveIndex);
            }
            if (string.IsNullOrWhiteSpace(Label) && !attributes.ContainsKey("aria-label") && !attributes.ContainsKey("aria-labelledby"))
            {
                attributes["aria-label"] = Text["Tags"].Value;
            }
            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _overlay = new(JS, () => InvokeAsync(() =>
        {
            CloseSuggestions();
            StateHasChanged();
        }), LoggerFactory);
        _module = new(JS, "./_content/Bzs.Blazor/Components/Form/BzsTagInput.razor.js", LoggerFactory);
        if (EditContext is { } editContext)
        {
            editContext.OnValidationRequested += ValidateOnSubmit;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        _tags = Normalize(Value ?? []);
        if (_pendingAddition is { } proposed && _tags.SequenceEqual(proposed, TagComparer))
        {
            _pendingAddition = null;
            _draft = string.Empty;
            CloseSuggestions();
        }
        if (!Editable)
        {
            CloseSuggestions();
        }
        PublishOptions();
        ValidateAccepted();
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed) return;
        if (!_connected)
        {
            _pasteReference ??= DotNetObjectReference.Create(new PasteHandler(this));
            _connected = await _module.TryInvokeVoidAsync("connect", _entry, _pasteReference);
        }
        await _overlay.AfterRenderAsync(_root);
        var active = ActiveIndex;
        if (!_disposed && active != _revealedIndex)
        {
            _revealedIndex = active;
            if (active >= 0) await _module.TryInvokeVoidAsync("reveal", _root, OptionId(active));
        }
    }

    private void OnInput(ChangeEventArgs args)
    {
        if (!Editable) return;
        _draft = args.Value?.ToString() ?? string.Empty;
        _pendingAddition = null;
        _browsing = false;
        PublishOptions(open: _draft.Trim().Length > 0);
    }

    private Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        if (!Editable || args.AltKey || args.CtrlKey || args.MetaKey || args.ShiftKey) return Task.CompletedTask;
        switch (args.Key)
        {
            case "ArrowDown":
            case "ArrowUp":
                if (!_options.IsOpen) PublishOptions(open: true);
                if (_browsing || args.Key == "ArrowUp") _options.HandleKey(args.Key);
                _browsing = true;
                break;
            case "Escape":
                CloseSuggestions();
                break;
            case "Enter":
                return ActiveIndex >= 0 && _options.ActiveOption is { } option
                    ? CommitAsync([option])
                    : CommitAsync(_draft.Split(Separators));
            case "Backspace" when _draft.Length == 0 && _tags.Length > 0:
                return RemoveAsync(_tags[^1]);
        }
        return Task.CompletedTask;
    }

    private void PublishOptions(bool open = false)
    {
        var query = _draft.Trim();
        _options.SetOptions(Normalize(Suggestions)
            .Where(option => option.Contains(query, StringComparison.OrdinalIgnoreCase) && !_tags.Contains(option, TagComparer))
            .ToArray());
        if (!Editable || _options.Options.Count == 0)
        {
            CloseSuggestions();
        }
        else if (open)
        {
            if (!_options.IsOpen) _options.Open();
            UpdateOverlay();
        }
        else
        {
            UpdateOverlay();
        }
    }

    private void CloseSuggestions()
    {
        _browsing = false;
        _options.Close();
        UpdateOverlay();
    }

    private void UpdateOverlay() => _overlay.SetDesiredState(_options.IsOpen, BzsPopoverPlacement.BottomStart,
        closeOnOutsideInteraction: true, closeOnEscape: true, restoreFocusOnBrowserClose: false);

    private async Task CommitAsync(IEnumerable<string> additions)
    {
        if (!Editable || _proposing || _disposed) return;
        var proposed = Normalize(_tags.Concat(additions));
        CloseSuggestions();
        if (proposed.Length == _tags.Length)
        {
            _draft = string.Empty;
            return;
        }

        _pendingAddition = proposed;
        await ProposeAsync(proposed);
    }

    private async Task RemoveAsync(string tag)
    {
        if (!Editable || _proposing || _disposed || !_tags.Contains(tag, TagComparer)) return;
        await ProposeAsync(_tags.Where(value => !TagComparer.Equals(value, tag)).ToArray());
        if (!_disposed && Editable)
        {
            await _module.TryInvokeVoidAsync("focus", _entry);
        }
    }

    private async Task ProposeAsync(string[] proposed)
    {
        _proposing = true;
        _validate = true;
        try
        {
            await ProposeValueAsync(Array.AsReadOnly(proposed));
        }
        finally
        {
            _proposing = false;
            if (!_disposed) ValidateAccepted();
        }
    }

    private void ValidateOnSubmit(object? sender, ValidationRequestedEventArgs args)
    {
        _validate = true;
        ValidateAccepted();
    }

    private void ValidateAccepted() => SetEntryErrors(
        _validate && Required && !Disabled && _tags.Length == 0 ? [Text["TagsRequired"].Value] : []);

    private static string[] Normalize(IEnumerable<string> tags) => tags
        .Where(static tag => !string.IsNullOrWhiteSpace(tag))
        .Select(static tag => tag.Trim())
        .Distinct(TagComparer)
        .ToArray();

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out IReadOnlyList<string> result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = Normalize(value?.Split(Separators) ?? []);
        validationErrorMessage = null;
        return true;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (EditContext is { } editContext) editContext.OnValidationRequested -= ValidateOnSubmit;
        try
        {
            if (_module.IsLoaded) await _module.TryInvokeVoidAsync("disconnect", _entry);
            await _module.DisposeAsync();
        }
        finally
        {
            _pasteReference?.Dispose();
            try { await _overlay.DisposeAsync(); }
            finally { ((IDisposable)this).Dispose(); }
        }
    }

    private sealed class PasteHandler(BzsTagInput component)
    {
        [JSInvokable]
        public Task PasteAsync(string combined) => component.InvokeAsync(async () =>
        {
            if (component._disposed || !component.Editable || component._proposing) return;
            // The clipboard contents are the draft until the parent accepts the proposal.
            component._draft = combined.ReplaceLineEndings(",");
            await component.CommitAsync(combined.Split(Separators));
            if (!component._disposed) component.StateHasChanged();
        });
    }
}
