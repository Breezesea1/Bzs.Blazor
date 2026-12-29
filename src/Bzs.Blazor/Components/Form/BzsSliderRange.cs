namespace Bzs.Blazor;

/// <summary>Represents the lower and upper endpoints of a numeric range.</summary>
/// <param name="Lower">The lower endpoint.</param>
/// <param name="Upper">The upper endpoint.</param>
public readonly record struct BzsSliderRange(decimal Lower, decimal Upper);
