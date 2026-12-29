namespace Bzs.Blazor;

/// <summary>Describes a named, modal decision. Only the affirmative command returns true.</summary>
/// <param name="Title">A non-empty title naming the operation.</param>
/// <param name="Message">The consequence of the operation.</param>
public sealed record BzsConfirmationOptions(string Title, string Message)
{
    /// <summary>Custom affirmative verb. Defaults to the localised Confirm label.</summary>
    public string? ConfirmText { get; init; }

    /// <summary>Custom cancellation verb. Defaults to the localised Cancel label.</summary>
    public string? CancelText { get; init; }

    /// <summary>Colour of the affirmative action.</summary>
    public BzsColor Color { get; init; } = BzsColor.Primary;

    /// <summary>Appearance inherited from the host unless explicitly overridden here.</summary>
    public BzsThemeOverrides? Appearance { get; init; }
}

/// <summary>Opens confirmations through the existing scoped dialog service.</summary>
public static class BzsConfirmationExtensions
{
    /// <summary>
    /// Requests one decision, initially focusing Cancel. Only a completed result
    /// with a true value authorizes the action. Navigation dismisses the request.
    /// </summary>
    public static Task<BzsDialogResult<bool>> ConfirmAsync(
        this IBzsDialogService dialogs,
        BzsConfirmationOptions options,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Message);
        if (!Enum.IsDefined(options.Color))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Unsupported confirmation colour.");
        }

        return dialogs.ShowAsync<BzsConfirmation, bool>(
            parameters => parameters.Add(content => content.Options, options),
            new BzsDialogOptions
            {
                Title = options.Title.Trim(),
                DismissOnNavigation = true,
                InitialFocusSelector = "[data-bzs-confirm-cancel]",
                Appearance = options.Appearance,
            },
            ct);
    }
}
