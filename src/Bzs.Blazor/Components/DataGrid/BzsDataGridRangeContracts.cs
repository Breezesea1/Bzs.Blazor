namespace Bzs.Blazor;

/// <summary>Resolves a range of records in the provider's filtered and sorted result.</summary>
public interface IBzsDataGridRangeProvider<TItem>
{
    /// <summary>Returns the inclusive range between two keys, in query order.</summary>
    /// <remarks>Apply the search, filters and sorts without applying the page bounds.</remarks>
    ValueTask<IReadOnlyList<TItem>> GetRangeAsync(BzsDataGridRangeRequest request, CancellationToken cancellationToken);
}

/// <summary>Identifies an inclusive selection range within a provider query.</summary>
public sealed class BzsDataGridRangeRequest
{
    internal BzsDataGridRangeRequest(BzsDataGridRequest query, object anchorKey, object targetKey)
    {
        Query = query;
        AnchorKey = anchorKey;
        TargetKey = targetKey;
    }

    /// <summary>Gets the displayed request. Ignore its page bounds when resolving the range.</summary>
    public BzsDataGridRequest Query { get; }

    /// <summary>Gets the key from the last ordinary selection gesture.</summary>
    public object AnchorKey { get; }

    /// <summary>Gets the key requested by the range gesture.</summary>
    public object TargetKey { get; }
}
