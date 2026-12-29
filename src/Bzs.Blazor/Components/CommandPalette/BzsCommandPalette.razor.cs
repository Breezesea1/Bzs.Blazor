using System.Globalization;
using Bzs.Blazor.Components.Structure;
using Microsoft.AspNetCore.Components.Web;

namespace Bzs.Blazor;

/// <summary>Filters and invokes commands in a controlled modal dialog.</summary>
public sealed partial class BzsCommandPalette : BzsComponentBase, IAsyncDisposable
{
    private readonly string _panelId = $"bzs-command-palette-{Guid.NewGuid():N}";
    private readonly string _searchId = $"bzs-command-search-{Guid.NewGuid():N}";
    private readonly string _listId = $"bzs-command-results-{Guid.NewGuid():N}";
    private List<Option> _results = [];
    private string _query = string.Empty;
    private string? _activeId;
    private ElementReference _host;
    private BzsJsModule? _events;
    private bool _attached;
    private bool _disposed;
    private bool _executing;
    private bool _lastOpen;
    private int _openGeneration;

    /// <summary>Whether the palette is open.</summary>
    [Parameter] public bool Open { get; set; }

    /// <summary>Requests opening from the shortcut, or closing after dismissal or execution.</summary>
    [Parameter] public EventCallback<bool> OpenChanged { get; set; }

    /// <summary>Available commands in display order. Ids must be unique.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsCommand> Commands { get; set; } = [];

    /// <summary>Invokes an enabled command by id. Closing is requested after this callback completes.</summary>
    [Parameter] public EventCallback<string> CommandInvoked { get; set; }

    /// <summary>Whether Ctrl+K and Command+K request opening outside editable elements.</summary>
    [Parameter] public bool EnableShortcut { get; set; } = true;

    /// <summary>Visible dialog title. Defaults to a localized heading.</summary>
    [Parameter] public string? Title { get; set; }

    private string PanelId => Id ?? (AdditionalAttributes?.TryGetValue("id", out var id) == true ? id?.ToString() : null) ?? _panelId;
    private string EffectiveTitle => string.IsNullOrWhiteSpace(Title) ? BzsStructureResources.Get("CommandPalette") : Title;
    private static string SearchLabel => BzsStructureResources.Get("SearchCommands");
    private static string ResultsLabel => BzsStructureResources.Get("CommandResults");
    private static string EmptyLabel => BzsStructureResources.Get("NoCommands");
    private string? ActiveOptionId => _results.Find(option => option.Command.Id == _activeId)?.ElementId;

    private IReadOnlyDictionary<string, object> DialogAttributes =>
        new Dictionary<string, object>(BuildAttributes("bzs-command-palette"), StringComparer.OrdinalIgnoreCase) { ["id"] = PanelId };

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Commands);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var command in Commands)
        {
            ArgumentNullException.ThrowIfNull(command);
            ArgumentException.ThrowIfNullOrWhiteSpace(command.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(command.Label);
            if (!ids.Add(command.Id))
            {
                throw new ArgumentException($"Command ids must be unique. Duplicate id '{command.Id}'.", nameof(Commands));
            }
        }

        if (Open != _lastOpen)
        {
            _lastOpen = Open;
            _openGeneration++;
            _query = string.Empty;
            _activeId = null;
        }

        UpdateResults();
    }

    private Task RequestOpenAsync() => Open ? Task.CompletedTask : OpenChanged.InvokeAsync(true);

    private void Filter(ChangeEventArgs args)
    {
        _query = args.Value?.ToString() ?? string.Empty;
        UpdateResults();
    }

    private void UpdateResults()
    {
        var term = _query.Trim();
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        _results = [];
        for (var index = 0; index < Commands.Count; index++)
        {
            var command = Commands[index];
            if (term.Length == 0 || Matches(command.Label) || Matches(command.Description) || Matches(command.Keywords))
            {
                _results.Add(new Option(command, $"{_listId}-{index.ToString(CultureInfo.InvariantCulture)}"));
            }
        }

        if (!_results.Exists(option => !option.Command.Disabled && option.Command.Id == _activeId))
        {
            _activeId = _results.Find(static option => !option.Command.Disabled)?.Command.Id;
        }

        bool Matches(string? text) => text is not null
            && compare.IndexOf(text, term, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    private Task HandleSearchKeyAsync(KeyboardEventArgs args)
    {
        if (_executing || args.AltKey || args.CtrlKey || args.MetaKey || args.ShiftKey)
        {
            return Task.CompletedTask;
        }

        if (args.Key == "Enter" && !args.Repeat && _results.Find(option => option.Command.Id == _activeId) is { } active)
        {
            return ExecuteAsync(active.Command);
        }

        if (args.Key is "ArrowDown" or "ArrowUp")
        {
            var enabled = _results.Where(static option => !option.Command.Disabled).ToList();
            if (enabled.Count > 0)
            {
                var position = enabled.FindIndex(option => option.Command.Id == _activeId);
                var offset = args.Key == "ArrowDown" ? 1 : -1;
                var next = position < 0 ? (offset > 0 ? 0 : enabled.Count - 1) : (position + offset + enabled.Count) % enabled.Count;
                _activeId = enabled[next].Command.Id;
            }
        }

        return Task.CompletedTask;
    }

    private async Task ExecuteAsync(BzsCommand command)
    {
        if (!Open || _executing || command.Disabled || !_results.Exists(option => option.Command == command))
        {
            return;
        }

        _executing = true;
        _activeId = command.Id;
        var generation = _openGeneration;
        try
        {
            await CommandInvoked.InvokeAsync(command.Id);
            if (!_disposed && Open && generation == _openGeneration)
            {
                await OpenChanged.InvokeAsync(false);
            }
        }
        finally
        {
            _executing = false;
        }
    }

    private static string Aria(bool value) => value ? "true" : "false";

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _attached)
        {
            return;
        }

        _events ??= new BzsJsModule(JS, "./_content/Bzs.Blazor/Components/CommandPalette/BzsCommandPalette.razor.js",
            options: new(TreatObjectDisposedAsTransient: true));
        _attached = await _events.TryInvokeVoidAsync("attach", _host);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _disposed = true;
        if (_events is null)
        {
            return;
        }

        try
        {
            if (_events.IsLoaded)
            {
                await _events.TryInvokeVoidAsync("detach", _host);
            }
        }
        finally
        {
            await _events.DisposeAsync();
        }
    }

    private sealed record Option(BzsCommand Command, string ElementId);
}
