namespace Bzs.Blazor;

/// <summary>A searchable command in a <see cref="BzsCommandPalette"/>.</summary>
/// <param name="Id">Stable command id emitted when the command runs.</param>
/// <param name="Label">Visible and searchable command name.</param>
/// <param name="Description">Optional searchable supporting text.</param>
/// <param name="Keywords">Optional additional search terms.</param>
/// <param name="Disabled">Whether the command is unavailable.</param>
public sealed record BzsCommand(string Id, string Label, string? Description = null, string? Keywords = null, bool Disabled = false);
