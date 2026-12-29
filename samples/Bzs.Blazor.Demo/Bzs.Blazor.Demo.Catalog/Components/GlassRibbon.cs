using System.Text;

namespace Bzs.Blazor.Demo.Client.Components;

// The preview and a copied Razor example use the same self-contained artwork.
internal static class GlassRibbon
{
    private static readonly string Artwork = ReadImage();

    internal static string Url { get; } = Encode(Artwork);
    internal static BzsOpticalSource Source { get; } = BzsOpticalSource.Image(Url);

    // Keep detail under controls near the top of tall previews, then fade
    // before a viewport-sized drawer can stretch the source's last pixel.
    private const string Bands = """
        <defs>
          <pattern id="fine" width="32" height="42" patternUnits="userSpaceOnUse" patternTransform="rotate(31)">
            <path fill="#d9f8ff" opacity=".86" d="M0 0h7v42H0zM12 0h2v42h-2z"/>
          </pattern>
          <radialGradient id="falloff">
            <stop offset=".68" stop-color="white"/>
            <stop offset=".98" stop-color="white" stop-opacity="0"/>
          </radialGradient>
          <mask id="detail"><rect width="1600" height="640" fill="url(#falloff)"/></mask>
        </defs>
        <rect width="1600" height="640" fill="url(#fine)" mask="url(#detail)"/>
        """;

    internal static BzsOpticalSource Muted { get; } = Preview(Artwork);
    internal static BzsOpticalSource FineStripes { get; } = Preview(
        Artwork.Replace("</svg>", Bands + "</svg>", StringComparison.Ordinal));

    // Let the current CSS theme show through the source itself. The GPU
    // sees the same alpha as the page even when the host changes themes.
    private static BzsOpticalSource Preview(string svg) => BzsOpticalSource.Image(
        Encode(svg.Replace("<svg ", "<svg opacity=\".34\" ", StringComparison.Ordinal)));

    private static string Encode(string svg) => "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));

    private static string ReadImage()
    {
        using var input = typeof(GlassRibbon).Assembly.GetManifestResourceStream("Optics.GlassRibbon.svg")
            ?? throw new InvalidOperationException("The glass ribbon is missing.");
        using var reader = new StreamReader(input);
        return reader.ReadToEnd();
    }
}
