namespace Bzs.Blazor;

/// <summary>Reports the record, stable key, and accessible name of an action in a list.</summary>
/// <typeparam name="TItem">The application record type.</typeparam>
/// <typeparam name="TKey">The stable identity type.</typeparam>
/// <param name="Key">The item key.</param>
/// <param name="Item">The current record.</param>
/// <param name="Name">The accessible name of its action.</param>
public sealed record BzsListItemActivation<TItem, TKey>(TKey Key, TItem Item, string Name)
    where TKey : notnull;
