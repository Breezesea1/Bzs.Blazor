namespace Bzs.Blazor;

/// <summary>One event in a record's history.</summary>
public sealed class BzsTimelineEntry
{
    /// <summary>Creates a timestamped event with a visible title and optional detail.</summary>
    /// <param name="timestamp">The event instant and its display offset.</param>
    /// <param name="title">The event title in the active language.</param>
    /// <param name="description">Optional event detail in the active language.</param>
    public BzsTimelineEntry(DateTimeOffset timestamp, string title, string? description = null)
    {
        Timestamp = timestamp;
        Title = title;
        Description = description;
    }

    /// <summary>Gets the event instant and its display offset.</summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>Gets the visible event title.</summary>
    public string Title { get; }

    /// <summary>Gets the optional event detail.</summary>
    public string? Description { get; }
}
