using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Bzs.Blazor.Effects;

/// <summary>Applies optional pointer attraction to dock commands without moving their hit targets.</summary>
public sealed partial class BzsEffectDock
{
    private string _targets = "";
    private bool _activated;
    private bool _activating;

    [Inject] private IJSRuntime JavaScript { get; set; } = default!;
    [Inject] private ILogger<BzsEffectDock> Logger { get; set; } = default!;
    [CascadingParameter] private BzsThemeContext? Theme { get; set; }

    /// <summary>Commands in display order.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsDockAction> Actions { get; set; } = [];

    /// <summary>Invokes the selected command by id.</summary>
    [Parameter] public EventCallback<string> ActionInvoked { get; set; }

    /// <summary>Names this group of commands.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Relative command size.</summary>
    [Parameter] public BzsSize Size { get; set; } = BzsSize.Medium;

    /// <summary>Enables pointer attraction on this dock.</summary>
    [Parameter] public bool Attraction { get; set; } = true;

    /// <summary>Ids of commands with attraction. Null enables attraction on every available command.</summary>
    [Parameter] public IReadOnlyCollection<string>? AttractedActionIds { get; set; }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Actions);
        _targets = Attraction && Theme?.Motion != BzsMotion.Off
            ? string.Join(',', Enumerable.Range(0, Actions.Count).Where(index => Actions[index] is { Disabled: false } action
                && (AttractedActionIds is null || AttractedActionIds.Contains(action.Id, StringComparer.Ordinal))))
            : "";
    }

    /// <inheritdoc />
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_activated || _activating || _targets.Length == 0)
        {
            return;
        }

        _activating = true;
        try
        {
            await using var module = await JavaScript.InvokeAsync<IJSObjectReference>(
                "import", "./_content/Bzs.Blazor.Effects/Components/Navigation/BzsEffectDock.razor.js");
            _activated = true;
        }
        catch (JSDisconnectedException)
        {
        }
        catch (OperationCanceledException)
        {
        }
        catch (JSException exception)
        {
            Logger.LogWarning(exception, "Could not activate dock attraction.");
        }
        finally
        {
            _activating = false;
        }
    }
}
