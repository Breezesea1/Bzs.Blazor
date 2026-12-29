namespace Bzs.Blazor;

/// <summary>Configures a fixed-height scroll window over a DataGrid query.</summary>
public sealed record BzsGridVirtualization
{
    /// <summary>Creates virtualisation settings in CSS pixels and overscan rows per edge.</summary>
    public BzsGridVirtualization(int viewportHeight = 360, int rowHeight = 44, int overscan = 3)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(viewportHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(rowHeight);
        ArgumentOutOfRangeException.ThrowIfNegative(overscan);
        if (Math.Ceiling((double)viewportHeight / rowHeight) + 1 + 2L * overscan > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(overscan));
        }

        ViewportHeight = viewportHeight;
        RowHeight = rowHeight;
        Overscan = overscan;
    }

    /// <summary>Gets the viewport block size in CSS pixels.</summary>
    public int ViewportHeight { get; }

    /// <summary>Gets the fixed block size of each row in CSS pixels.</summary>
    public int RowHeight { get; }

    /// <summary>Gets the number of additional rows requested at each edge.</summary>
    public int Overscan { get; }
}
