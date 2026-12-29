namespace Bzs.Blazor;

/// <summary>Represents the inclusive start and end dates of a calendar range.</summary>
/// <param name="Start">The first date.</param>
/// <param name="End">The last date.</param>
public readonly record struct BzsDateRange(DateOnly Start, DateOnly End);
