using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Displays the current state of an application-controlled asynchronous operation.</summary>
public sealed partial class BzsTaskStatus : BzsComponentBase
{
    private ElementReference _summary;
    private bool _retryInProgress;

    [Inject] private IStringLocalizer<BzsFeedbackResources> Localizer { get; set; } = default!;

    /// <summary>Gets or sets the state accepted by the application.</summary>
    [Parameter] public BzsTaskStatusState State { get; set; }

    /// <summary>Gets or sets the explanation for the current state. Defaults to a localized status.</summary>
    [Parameter] public string? Message { get; set; }

    /// <summary>Gets or sets the label of the failed-state retry action.</summary>
    [Parameter] public string? RetryText { get; set; }

    /// <summary>Gets or sets the request for the application to retry the failed operation.</summary>
    [Parameter] public EventCallback RetryRequested { get; set; }

    /// <summary>Gets or sets result content and next actions displayed after success.</summary>
    [Parameter] public RenderFragment? ResultContent { get; set; }

    private bool IsPending => State == BzsTaskStatusState.Pending;

    private IReadOnlyDictionary<string, object> RootAttributes => new Dictionary<string, object>(
        BuildAttributes("bzs-task-status"), StringComparer.OrdinalIgnoreCase)
    {
        ["data-bzs-color"] = State switch
        {
            BzsTaskStatusState.Failed => "error",
            BzsTaskStatusState.Succeeded => "success",
            _ => "info",
        },
        ["data-bzs-task-pending"] = IsPending ? "true" : "false",
    };

    private string EffectiveMessage => string.IsNullOrWhiteSpace(Message) ? Localizer[State switch
    {
        BzsTaskStatusState.Idle => "TaskIdle",
        BzsTaskStatusState.Pending => "TaskPending",
        BzsTaskStatusState.Failed => "TaskFailed",
        BzsTaskStatusState.Succeeded => "TaskSucceeded",
        _ => throw new ArgumentOutOfRangeException(nameof(State)),
    }].Value : Message.Trim();

    private string EffectiveRetryText => string.IsNullOrWhiteSpace(RetryText) ? Localizer["TaskRetry"].Value : RetryText.Trim();

    private BzsIconData StatusIcon => State switch
    {
        BzsTaskStatusState.Idle => BzsIcons.Info,
        BzsTaskStatusState.Pending => BzsIcons.Loader,
        BzsTaskStatusState.Failed => BzsIcons.Error,
        BzsTaskStatusState.Succeeded => BzsIcons.Success,
        _ => throw new ArgumentOutOfRangeException(nameof(State)),
    };

    private async Task RequestRetryAsync()
    {
        if (State != BzsTaskStatusState.Failed || _retryInProgress || !RetryRequested.HasDelegate)
        {
            return;
        }

        _retryInProgress = true;
        try
        {
            // The summary stays mounted when the retry action is replaced by the result.
            await _summary.FocusAsync(preventScroll: true);
            await RetryRequested.InvokeAsync();
        }
        finally
        {
            _retryInProgress = false;
        }
    }
}

/// <summary>The state of an application-controlled asynchronous operation.</summary>
public enum BzsTaskStatusState
{
    /// <summary>Ready to start.</summary>
    Idle,

    /// <summary>Work is in progress.</summary>
    Pending,

    /// <summary>Work failed.</summary>
    Failed,

    /// <summary>Work finished successfully.</summary>
    Succeeded,
}
