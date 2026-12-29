using System.Runtime.InteropServices;
using SharpAstro.Png;

namespace Bzs.Blazor.BrowserTests;

// The baseline refresh script uses this decoder from the browser test assembly.
public sealed class PngScreenshot
{
    private readonly byte[] _rgba;

    private PngScreenshot(byte[] rgba, int width, int height)
    {
        _rgba = rgba;
        Width = width;
        Height = height;
    }

    public int Width { get; }

    public int Height { get; }

    public ScreenshotPixel this[int x, int y] => GetRowSpan(y)[x];

    internal ReadOnlySpan<ScreenshotPixel> GetRowSpan(int y) =>
        MemoryMarshal.Cast<byte, ScreenshotPixel>((ReadOnlySpan<byte>)_rgba)
            .Slice(checked(y * Width), Width);

    public static PngScreenshot Load(byte[] png)
    {
        if (!PngImageDecoder.TryDecodeRgba8(png, out var rgba, out var width, out var height))
        {
            throw new InvalidDataException("The screenshot could not be decoded as an RGBA8 PNG.");
        }

        return new(rgba, width, height);
    }
}

[StructLayout(LayoutKind.Sequential)]
public readonly struct ScreenshotPixel(byte red, byte green, byte blue, byte alpha = 255)
{
    public readonly byte R = red;
    public readonly byte G = green;
    public readonly byte B = blue;
    public readonly byte A = alpha;

    public override string ToString() => $"RGBA({R}, {G}, {B}, {A})";
}
