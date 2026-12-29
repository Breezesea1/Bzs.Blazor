namespace Bzs.Blazor;

/// <summary>Names a colour in a picker palette.</summary>
/// <param name="Label">The accessible and visible swatch name.</param>
/// <param name="Value">The colour as six hexadecimal digits prefixed by #.</param>
public sealed record BzsColorSwatch(string Label, string Value);
