namespace Bzs.Blazor;

/// <summary>A step in an application-controlled workflow.</summary>
/// <param name="Id">Stable step id.</param>
/// <param name="Label">Visible and accessible step label.</param>
/// <param name="Disabled">Whether the user can request navigation to the step.</param>
public sealed record BzsStep(string Id, string Label, bool Disabled = false);
