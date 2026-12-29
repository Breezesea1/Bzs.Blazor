using Bzs.Blazor.Components.Form;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;

namespace Bzs.Blazor;

/// <summary>Adds an interactive drop target around one <see cref="BzsFileUpload"/>.</summary>
public sealed partial class BzsDropZone : BzsComponentBase, IAsyncDisposable
{
    private const string ModulePath = "./_content/Bzs.Blazor/Components/Form/BzsDropZone.razor.js";
    private readonly string _descriptionId = $"bzs-drop-zone-{Guid.NewGuid():N}-description";
    private ElementReference _zone;
    private BzsJsModule? _interop;
    private bool _attached;
    private bool _disposed;

    [Inject] private IJSRuntime JsRuntime { get; set; } = default!;
    [Inject] private ILoggerFactory? LoggerFactory { get; set; }
    [Inject] private IStringLocalizer<BzsFileUploadResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the accessible name of the drop zone.</summary>
    [Parameter] public string? Label { get; set; }

    /// <summary>Gets or sets the visible instructions for dropping or selecting files.</summary>
    [Parameter] public string? Description { get; set; }

    /// <summary>Gets or sets the content containing the file picker.</summary>
    [Parameter, EditorRequired] public RenderFragment? ChildContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-drop-zone");
    private string EffectiveLabel => string.IsNullOrWhiteSpace(Label) ? Localizer["DropZoneLabel"].Value : Label.Trim();
    private string EffectiveDescription => string.IsNullOrWhiteSpace(Description)
        ? Localizer["DropZoneDescription"].Value
        : Description.Trim();

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_disposed || _attached)
        {
            return;
        }

        _interop ??= new BzsJsModule(JsRuntime, ModulePath, LoggerFactory,
            new BzsJsModuleOptions(TreatInvalidOperationDuringImportAsTransient: true));
        _attached = await _interop.TryInvokeVoidAsync("attach", _zone);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        if (_interop is not null)
        {
            if (_attached)
            {
                await _interop.TryInvokeVoidAsync("detach", _zone);
            }

            await _interop.DisposeAsync();
        }
    }
}
