namespace Bzs.Blazor.Site.Client.Components;

internal static class BatchDetailsSource
{
    private const string ResourceName = "Bzs.Blazor.Site.Catalog.BatchDetailsWorkbench.razor";
    private const string DefaultSummary = "= BzsDataGridAggregate.Sum;";
    private static readonly Lazy<string> Source = new(ReadSource);

    internal static string ForSummary(BzsDataGridAggregate summary)
        => summary == BzsDataGridAggregate.Average
            ? Source.Value.Replace(DefaultSummary, "= BzsDataGridAggregate.Average;", StringComparison.Ordinal)
            : Source.Value;

    private static string ReadSource()
    {
        using var source = typeof(BatchDetailsWorkbench).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The Batch Details Razor sample is missing from {ResourceName}.");
        using var reader = new StreamReader(source);
        return reader.ReadToEnd();
    }
}
