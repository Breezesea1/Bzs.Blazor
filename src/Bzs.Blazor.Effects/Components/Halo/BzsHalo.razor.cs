using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Wraps content in a decorative halo that follows a mouse or pen.</summary>
public sealed partial class BzsHalo
{
    [Inject] private IJSRuntime JavaScript { get; set; } = default!;
    [Inject] private ILogger<BzsHalo> Logger { get; set; } = default!;
    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>Gets or sets the content shown inside the halo.</summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>Gets or sets attributes applied to the halo's root element.</summary>
    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        try
        {
            // The element owns its browser lifetime. The import only registers its definition.
            await using var module = await JavaScript.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Bzs.Blazor.Effects/Components/Halo/BzsHalo.razor.js");
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Could not activate the interactive BzsHalo.");
        }
    }
}
