using System.Globalization;

namespace Bzs.Blazor;

/// <summary>Provides controlled, accessible disclosure sections while keeping their contents mounted.</summary>
public sealed partial class BzsAccordion : BzsComponentBase, IAsyncDisposable
{
    private readonly string _prefix = $"bzs-accordion-{Guid.NewGuid():N}";
    private HashSet<string> _expanded = new(StringComparer.Ordinal);
    private ElementReference _root;
    private BzsJsModule? _keyboard;
    private bool _attached;
    private bool _disposed;

    /// <summary>Ordered section definitions with unique ids.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsAccordionSection> Items { get; set; } = [];

    /// <summary>Ids of the sections the caller has opened.</summary>
    [Parameter] public IReadOnlyCollection<string> ExpandedIds { get; set; } = [];

    /// <summary>Requests a replacement set of expanded ids.</summary>
    [Parameter] public EventCallback<IReadOnlyCollection<string>> ExpandedIdsChanged { get; set; }

    /// <summary>Whether opening a section can keep other sections open in the next request.</summary>
    [Parameter] public bool AllowMultiple { get; set; }

    /// <summary>Heading level in the enclosing document, from 1 to 6.</summary>
    [Parameter] public int HeadingLevel { get; set; } = 3;

    /// <summary>Contents of each section. Collapsed content remains mounted.</summary>
    [Parameter] public RenderFragment<BzsAccordionSection>? SectionContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes =>
        new Dictionary<string, object>(BuildAttributes("bzs-accordion"), StringComparer.OrdinalIgnoreCase) { ["data-bzs-accordion"] = string.Empty };

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Items);
        ArgumentNullException.ThrowIfNull(ExpandedIds);
        if (HeadingLevel is < 1 or > 6)
        {
            throw new ArgumentOutOfRangeException(nameof(HeadingLevel), "Heading levels must be between 1 and 6.");
        }

        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in Items)
        {
            ArgumentNullException.ThrowIfNull(item);
            ArgumentException.ThrowIfNullOrWhiteSpace(item.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(item.Label);
            if (!ids.Add(item.Id))
            {
                throw new ArgumentException($"Section ids must be unique. Duplicate id '{item.Id}'.", nameof(Items));
            }
        }

        _expanded = ExpandedIds.ToHashSet(StringComparer.Ordinal);
    }

    private string ElementId(string part, int index) => $"{_prefix}-{part}-{index.ToString(CultureInfo.InvariantCulture)}";

    private Task RequestToggleAsync(BzsAccordionSection section)
    {
        if (section.Disabled)
        {
            return Task.CompletedTask;
        }

        IReadOnlyCollection<string> next = _expanded.Contains(section.Id)
            ? _expanded.Where(id => id != section.Id).ToArray()
            : AllowMultiple ? [.. _expanded, section.Id] : [section.Id];
        return ExpandedIdsChanged.InvokeAsync(next);
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _attached)
        {
            return;
        }

        _keyboard ??= new BzsJsModule(JS, "./_content/Bzs.Blazor/Components/Accordion/BzsAccordion.razor.js",
            options: new(TreatObjectDisposedAsTransient: true));
        _attached = await _keyboard.TryInvokeVoidAsync("attach", _root);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _disposed = true;
        if (_keyboard is null)
        {
            return;
        }

        try
        {
            if (_keyboard.IsLoaded)
            {
                await _keyboard.TryInvokeVoidAsync("detach", _root);
            }
        }
        finally
        {
            await _keyboard.DisposeAsync();
        }
    }
}
