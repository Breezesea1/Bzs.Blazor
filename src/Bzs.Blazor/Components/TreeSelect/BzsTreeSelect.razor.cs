using System.Diagnostics.CodeAnalysis;
using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Chooses an available leaf by stable id and presents its full label path.</summary>
public sealed partial class BzsTreeSelect
{
    private Dictionary<string, Destination> _destinations = new(StringComparer.Ordinal);
    private IReadOnlyCollection<string> _expanded = [];
    private Destination? _selected;
    private BzsAnchoredOverlaySession _overlay = default!;
    private BzsJsModule? _module;
    private ElementReference _root;
    private ElementReference _panel;
    private bool _hasChoices;
    private bool _open;
    private bool _focusPending;
    private bool _proposing;
    private bool _validate;
    private bool _disposed;

    [Inject] private IStringLocalizer<CollectionResources> Text { get; set; } = default!;

    /// <summary>Gets or sets the hierarchy of available choices. Ids must be unique throughout the tree.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsTreeNode> Nodes { get; set; } = [];

    private string PathId => $"{InputId}-path";
    private string LabelId => $"{InputId}-label";
    private string PanelId => $"{InputId}-tree";
    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Text["TreeSelectChoose"].Value : Label;
    private bool Editable => !Disabled && !ReadOnly;

    private IReadOnlyDictionary<string, object> TriggerAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(
                BuildInputAttributes("bzs-input bzs-tree-select__trigger", "button", supportsReadOnly: false),
                StringComparer.OrdinalIgnoreCase)
            {
                ["aria-haspopup"] = "dialog",
                ["aria-expanded"] = _open ? "true" : "false",
                ["data-bzs-anchor"] = "true",
            };
            attributes.Remove("name");
            attributes.Remove("required");
            attributes.Remove("aria-required");
            attributes.Remove("placeholder");
            if (_open) attributes["aria-controls"] = PanelId;
            if (_selected is not null)
            {
                attributes["aria-describedby"] = attributes.TryGetValue("aria-describedby", out var description)
                    ? $"{description} {PathId}" : PathId;
            }
            if (!attributes.ContainsKey("aria-label") && !attributes.ContainsKey("aria-labelledby"))
            {
                if (string.IsNullOrWhiteSpace(Label)) attributes["aria-label"] = EffectiveLabel;
                else attributes["aria-labelledby"] = LabelId;
            }
            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        _overlay = new(JS, HandleCloseAsync, LoggerFactory);
        if (EditContext is { } context) context.OnValidationRequested += ValidateOnSubmit;
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        ArgumentNullException.ThrowIfNull(Nodes);
        _destinations = new(StringComparer.Ordinal);
        _hasChoices = false;
        ReadHierarchy(Nodes, [], new(StringComparer.Ordinal), available: true);
        _selected = Value is { } key ? _destinations.GetValueOrDefault(key) : null;
        if (!Editable) _open = false;
        ValidateAccepted();
        UpdateOverlay();
    }

    private void ReadHierarchy(IReadOnlyList<BzsTreeNode> nodes, List<BzsTreeNode> parents, HashSet<string> keys, bool available)
    {
        foreach (var node in nodes)
        {
            ArgumentNullException.ThrowIfNull(node);
            ArgumentException.ThrowIfNullOrWhiteSpace(node.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(node.Label);
            if (!keys.Add(node.Id))
            {
                throw new ArgumentException($"Tree node ids must be unique. Duplicate id '{node.Id}'.", nameof(Nodes));
            }
            var enabled = available && !node.Disabled;
            if (node.Children is { Count: > 0 } children)
            {
                parents.Add(node);
                ReadHierarchy(children, parents, keys, enabled);
                parents.RemoveAt(parents.Count - 1);
            }
            else
            {
                _hasChoices |= enabled;
                _destinations.Add(node.Id, new(node.Id, enabled,
                    string.Join(" / ", parents.Select(parent => parent.Label).Append(node.Label)),
                    parents.Select(parent => parent.Id).ToArray()));
            }
        }
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed) return;
        await _overlay.AfterRenderAsync(_root);
        if (_disposed || !_open || !_focusPending) return;
        _focusPending = false;
        _module ??= new(JS, "./_content/Bzs.Blazor/Components/TreeSelect/BzsTreeSelect.razor.js", LoggerFactory);
        await _module.TryInvokeVoidAsync("focusChoice", _panel);
    }

    private Task ToggleAsync()
    {
        if (!Editable || _proposing || _disposed) return Task.CompletedTask;
        if (_open) return CancelAsync();

        _expanded = _selected?.AncestorIds ?? [];
        _open = true;
        _focusPending = true;
        UpdateOverlay();
        return Task.CompletedTask;
    }

    private void Expand(IReadOnlyCollection<string> branches)
    {
        if (Editable && _open && !_disposed) _expanded = branches;
    }

    private async Task SelectAsync(string id)
    {
        if (_disposed || !Editable || !_open || _proposing || !_destinations.TryGetValue(id, out var destination) || !destination.Enabled)
        {
            return;
        }

        _proposing = true;
        _validate = true;
        try
        {
            await ProposeValueAsync(id);
            if (_disposed) return;
            ValidateAccepted();
            await _overlay.RequestCloseAsync(restoreFocus: true);
        }
        finally
        {
            _proposing = false;
        }
    }

    private Task CancelAsync() => _overlay.RequestCloseAsync(restoreFocus: true);

    private Task HandleCloseAsync() => InvokeAsync(() =>
    {
        if (_disposed || !_open) return;
        _open = false;
        _focusPending = false;
        UpdateOverlay();
        StateHasChanged();
    });

    private void UpdateOverlay() => _overlay.SetDesiredState(_open, BzsPopoverPlacement.BottomStart,
        closeOnOutsideInteraction: true, closeOnEscape: true, restoreFocusOnBrowserClose: true);

    private void ValidateOnSubmit(object? sender, ValidationRequestedEventArgs args)
    {
        _validate = true;
        ValidateAccepted();
    }

    private void ValidateAccepted()
    {
        string? message = null;
        if (!Disabled)
        {
            if (!string.IsNullOrEmpty(Value) && _selected is not { Enabled: true }) message = Text["TreeSelectInvalid"];
            else if (_validate && Required && _selected is null) message = Text["TreeSelectRequired"];
        }
        SetEntryErrors(message is null ? [] : [message]);
    }

    /// <inheritdoc />
    protected override bool TryParseValueFromString(string? value, out string? result,
        [NotNullWhen(false)] out string? validationErrorMessage)
    {
        result = string.IsNullOrEmpty(value) ? null : value;
        var valid = result is null ? !Required : _destinations.TryGetValue(result, out var choice) && choice.Enabled;
        validationErrorMessage = valid ? null : Text["TreeSelectInvalid"].Value;
        return valid;
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            if (_module is not null) await _module.DisposeAsync();
        }
        finally
        {
            try { await _overlay.DisposeAsync(); }
            finally { ((IDisposable)this).Dispose(); }
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && EditContext is { } context) context.OnValidationRequested -= ValidateOnSubmit;
        base.Dispose(disposing);
    }

    private sealed record Destination(string Id, bool Enabled, string Path, string[] AncestorIds);
}
