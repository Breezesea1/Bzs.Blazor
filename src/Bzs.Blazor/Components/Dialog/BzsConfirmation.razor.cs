using Bzs.Blazor.Localization;
using Microsoft.Extensions.Localization;

namespace Bzs.Blazor;

/// <summary>Decision content for a confirmation opened via the scoped dialog service.</summary>
public sealed partial class BzsConfirmation : BzsComponentBase
{
    [Inject] private IStringLocalizer<BzsBlazorResources> Localizer { get; set; } = default!;
    [CascadingParameter] private BzsDialogContext<bool> Dialog { get; set; } = default!;

    /// <summary>Decision and action labels passed by the caller.</summary>
    [Parameter, EditorRequired] public BzsConfirmationOptions Options { get; set; } = default!;

    private IReadOnlyDictionary<string, object> RootAttributes => BuildAttributes("bzs-confirmation");
    private string CancelLabel => string.IsNullOrWhiteSpace(Options.CancelText)
        ? Localizer["ConfirmationCancel"].Value : Options.CancelText.Trim();
    private string ConfirmLabel => string.IsNullOrWhiteSpace(Options.ConfirmText)
        ? Localizer["ConfirmationAccept"].Value : Options.ConfirmText.Trim();

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        ArgumentNullException.ThrowIfNull(Options);
        if (Dialog is null)
        {
            throw new InvalidOperationException("Open BzsConfirmation through IBzsDialogService.ConfirmAsync.");
        }
    }

    private void Cancel() => Dialog.Cancel();
    private void Confirm() => Dialog.Complete(true);
}
