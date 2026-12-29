using System.ComponentModel;
using System.Globalization;
using Bzs.Blazor.Components.Structure;

namespace Bzs.Blazor;

/// <summary>Arranges two panes with a controlled, keyboard and pointer operated divider.</summary>
public sealed partial class BzsSplitter : BzsComponentBase, IAsyncDisposable
{
    private readonly string _firstPaneId = $"bzs-splitter-first-{Guid.NewGuid():N}";
    private ElementReference _panes;
    private BzsJsModule? _interaction;
    private DotNetObjectReference<BzsSplitter>? _reference;
    private bool _attached;
    private bool _disposed;

    /// <summary>Axis along which the first and second panes are arranged.</summary>
    [Parameter] public BzsSplitterOrientation Orientation { get; set; } = BzsSplitterOrientation.Horizontal;

    /// <summary>Accepted share of the available pane space, in percent, for the first pane.</summary>
    [Parameter] public double FirstPaneSize { get; set; } = 50;

    /// <summary>Smallest allowed first pane share, in percent.</summary>
    [Parameter] public double MinimumFirstPaneSize { get; set; } = 15;

    /// <summary>Largest allowed first pane share, in percent.</summary>
    [Parameter] public double MaximumFirstPaneSize { get; set; } = 85;

    /// <summary>Percentage points added or removed by an arrow key.</summary>
    [Parameter] public double KeyboardStep { get; set; } = 5;

    /// <summary>Requests a first pane percentage on pointer release or a keyboard command.</summary>
    [Parameter] public EventCallback<double> FirstPaneSizeChanged { get; set; }

    /// <summary>Accessible name for the divider.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Actions above the panes, spanning the entire splitter.</summary>
    [Parameter] public RenderFragment? Toolbar { get; set; }

    /// <summary>Content before the divider in logical reading order.</summary>
    [Parameter] public RenderFragment? FirstPane { get; set; }

    /// <summary>Content after the divider in logical reading order.</summary>
    [Parameter] public RenderFragment? SecondPane { get; set; }

    private bool IsHorizontal => Orientation == BzsSplitterOrientation.Horizontal;
    private double AcceptedSize => Math.Clamp(FirstPaneSize, MinimumFirstPaneSize, MaximumFirstPaneSize);
    private string SizeLabel => BzsStructureResources.Format("PaneSize", AcceptedSize / 100);
    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-splitter");
    private string EffectiveName => string.IsNullOrWhiteSpace(AccessibleName)
        ? BzsStructureResources.Get("ResizePanes") : AccessibleName.Trim();

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (!Enum.IsDefined(Orientation))
        {
            throw new ArgumentOutOfRangeException(nameof(Orientation));
        }

        ValidatePercent(FirstPaneSize, nameof(FirstPaneSize));
        ValidatePercent(MinimumFirstPaneSize, nameof(MinimumFirstPaneSize));
        ValidatePercent(MaximumFirstPaneSize, nameof(MaximumFirstPaneSize));
        ValidatePercent(KeyboardStep, nameof(KeyboardStep));
        if (MaximumFirstPaneSize < MinimumFirstPaneSize)
        {
            throw new ArgumentOutOfRangeException(nameof(MaximumFirstPaneSize), "The maximum must be at least the minimum.");
        }
        if (KeyboardStep <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(KeyboardStep), "The keyboard step must be positive.");
        }
    }

    private static void ValidatePercent(double value, string parameter)
    {
        if (!double.IsFinite(value) || value is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(parameter, value, "The value must be between 0 and 100.");
        }
    }

    private static string Number(double value) => value.ToString("G", CultureInfo.InvariantCulture);

    /// <summary>Receives a constrained size proposal from the browser.</summary>
    [JSInvokable, EditorBrowsable(EditorBrowsableState.Never)]
    public Task NotifySizeRequestedAsync(double size)
    {
        if (_disposed || !double.IsFinite(size))
        {
            return Task.CompletedTask;
        }

        var requested = Math.Clamp(size, MinimumFirstPaneSize, MaximumFirstPaneSize);
        return requested == AcceptedSize ? Task.CompletedTask : FirstPaneSizeChanged.InvokeAsync(requested);
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _attached)
        {
            return;
        }

        _interaction ??= new BzsJsModule(JS, "./_content/Bzs.Blazor/Components/Splitter/BzsSplitter.razor.js",
            options: new(TreatObjectDisposedAsTransient: true));
        _reference ??= DotNetObjectReference.Create(this);
        _attached = await _interaction.TryInvokeVoidAsync("attach", _panes, _reference);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        _disposed = true;
        if (_interaction is null)
        {
            return;
        }

        try
        {
            if (_interaction.IsLoaded)
            {
                await _interaction.TryInvokeVoidAsync("detach", _panes);
            }
        }
        finally
        {
            _reference?.Dispose();
            await _interaction.DisposeAsync();
        }
    }
}

/// <summary>Axis joining the two splitter panes.</summary>
public enum BzsSplitterOrientation
{
    /// <summary>Side-by-side panes with a vertical divider.</summary>
    Horizontal,
    /// <summary>Stacked panes with a horizontal divider.</summary>
    Vertical,
}
