using Bzs.Blazor.Components.Structure;

namespace Bzs.Blazor;

/// <summary>Groups frequently used actions on a compact elevated surface.</summary>
public sealed partial class BzsDock : BzsComponentBase
{
    /// <summary>Ordered actions. Ids must be unique within the dock.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsDockAction> Actions { get; set; } = [];

    /// <summary>Invokes an enabled action by its stable id.</summary>
    [Parameter] public EventCallback<string> ActionInvoked { get; set; }

    /// <summary>Names the action group. Defaults to a localized label.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Relative action size within the current density.</summary>
    [Parameter] public BzsSize Size { get; set; } = BzsSize.Medium;

    private IReadOnlyDictionary<string, object> RootAttributes
    {
        get
        {
            var attributes = new Dictionary<string, object>(BuildAttributes("bzs-dock"), StringComparer.OrdinalIgnoreCase)
            {
                ["role"] = "group",
                ["data-bzs-size"] = BzsAppearanceNames.Name(Size),
            };
            if (!string.IsNullOrWhiteSpace(AccessibleName))
            {
                attributes["aria-label"] = AccessibleName.Trim();
            }
            else
            {
                attributes.TryAdd("aria-label", BzsStructureResources.Get("Dock"));
            }

            return attributes;
        }
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Actions);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var action in Actions)
        {
            ArgumentNullException.ThrowIfNull(action);
            ArgumentException.ThrowIfNullOrWhiteSpace(action.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(action.Label);
            if (!ids.Add(action.Id))
            {
                throw new ArgumentException($"Dock action ids must be unique. Duplicate id '{action.Id}'.", nameof(Actions));
            }
        }
    }

    private Task InvokeAsync(BzsDockAction action) => action.Disabled ? Task.CompletedTask : ActionInvoked.InvokeAsync(action.Id);
}
