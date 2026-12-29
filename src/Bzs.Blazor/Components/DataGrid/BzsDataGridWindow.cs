namespace Bzs.Blazor;

/// <summary>Identifies a contiguous window within the provider's ordered, filtered result.</summary>
public sealed record BzsDataGridWindow
{
    /// <summary>Creates a window with a zero-based start and positive requested count.</summary>
    public BzsDataGridWindow(int startIndex, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(startIndex);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);
        StartIndex = startIndex;
        Count = count;
    }

    /// <summary>Gets the zero-based start index.</summary>
    public int StartIndex { get; }

    /// <summary>Gets the requested count, which may extend beyond the end of the result.</summary>
    public int Count { get; }
}
