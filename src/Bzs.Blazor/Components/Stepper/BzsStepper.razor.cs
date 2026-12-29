using System.Globalization;
using Bzs.Blazor.Components.Structure;

namespace Bzs.Blazor;

/// <summary>Presents steps and optionally keeps each step's draft content mounted.</summary>
public sealed partial class BzsStepper : BzsComponentBase
{
    private readonly string _panelPrefix = $"bzs-stepper-panel-{Guid.NewGuid():N}";
    private HashSet<string> _completed = new(StringComparer.Ordinal);

    /// <summary>Ordered steps with unique, stable ids.</summary>
    [Parameter, EditorRequired] public IReadOnlyList<BzsStep> Steps { get; set; } = [];

    /// <summary>Id of the accepted current step.</summary>
    [Parameter] public string? CurrentId { get; set; }

    /// <summary>Requests a change to an enabled step.</summary>
    [Parameter] public EventCallback<string> CurrentIdChanged { get; set; }

    /// <summary>Ids of steps that the application marks complete.</summary>
    [Parameter] public IReadOnlyCollection<string> CompletedIds { get; set; } = [];

    /// <summary>Names the step navigation landmark.</summary>
    [Parameter] public string? AccessibleName { get; set; }

    /// <summary>Optional content for each step. Inactive content remains mounted and hidden.</summary>
    [Parameter] public RenderFragment<BzsStep>? StepContent { get; set; }

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-stepper");
    private string NavigationLabel => string.IsNullOrWhiteSpace(AccessibleName)
        ? BzsStructureResources.Get("WorkflowSteps") : AccessibleName.Trim();
    private static string CompletedLabel => BzsStructureResources.Get("CompletedStep");

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Steps);
        ArgumentNullException.ThrowIfNull(CompletedIds);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var step in Steps)
        {
            ArgumentNullException.ThrowIfNull(step);
            ArgumentException.ThrowIfNullOrWhiteSpace(step.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(step.Label);
            if (!ids.Add(step.Id))
            {
                throw new ArgumentException($"Step ids must be unique. Duplicate id '{step.Id}'.", nameof(Steps));
            }
        }

        _completed = CompletedIds.ToHashSet(StringComparer.Ordinal);
    }

    private Task RequestStepAsync(BzsStep step) => step.Disabled || step.Id == CurrentId
        ? Task.CompletedTask : CurrentIdChanged.InvokeAsync(step.Id);

    private string PanelId(int index) => $"{_panelPrefix}-{index.ToString(CultureInfo.InvariantCulture)}";
}
