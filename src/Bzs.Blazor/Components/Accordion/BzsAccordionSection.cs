namespace Bzs.Blazor;

/// <summary>A titled section of a <see cref="BzsAccordion"/>.</summary>
/// <param name="Id">Stable section id.</param>
/// <param name="Label">Visible and accessible header label.</param>
/// <param name="Disabled">Whether users can toggle this section.</param>
public sealed record BzsAccordionSection(string Id, string Label, bool Disabled = false);
