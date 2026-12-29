namespace Bzs.Blazor;

/// <summary>Configures the local fixed-height rendering window for a list.</summary>
public sealed record BzsListVirtualization
{
    /// <summary>Creates a rendering window with sizes in CSS pixels and overscan per edge.</summary>
    public BzsListVirtualization(int viewportHeight = 360, int itemHeight = 44, int overscan = 3)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(viewportHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(itemHeight);
        ArgumentOutOfRangeException.ThrowIfNegative(overscan);
        if (Math.Ceiling((double)viewportHeight / itemHeight) + 1 + 2L * overscan > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(overscan));
        }
        ViewportHeight = viewportHeight;
        ItemHeight = itemHeight;
        Overscan = overscan;
    }

    /// <summary>Gets the maximum viewport block size in CSS pixels.</summary>
    public int ViewportHeight { get; }

    /// <summary>Gets the fixed block size of each item in CSS pixels.</summary>
    public int ItemHeight { get; }

    /// <summary>Gets the number of extra items rendered at each edge of the viewport.</summary>
    public int Overscan { get; }
}
