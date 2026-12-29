namespace Bzs.Blazor;

/// <summary>A named, stable item in a <see cref="BzsCarousel"/>.</summary>
/// <param name="Id">Stable unique item identifier.</param>
/// <param name="Label">Name used when announcing the current item.</param>
public sealed record BzsCarouselItem(string Id, string Label);
