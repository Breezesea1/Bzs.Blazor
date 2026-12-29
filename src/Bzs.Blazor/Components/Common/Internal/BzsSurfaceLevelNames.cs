namespace Bzs.Blazor;

internal static class BzsSurfaceLevelNames
{
    public static string Name(BzsSurfaceLevel level) => level switch
    {
        BzsSurfaceLevel.Flat => "flat",
        BzsSurfaceLevel.Raised => "raised",
        BzsSurfaceLevel.Inset => "inset",
        BzsSurfaceLevel.Elevated => "elevated",
        BzsSurfaceLevel.Floating => "floating",
        BzsSurfaceLevel.Modal => "modal",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "The surface level is not supported."),
    };
}
