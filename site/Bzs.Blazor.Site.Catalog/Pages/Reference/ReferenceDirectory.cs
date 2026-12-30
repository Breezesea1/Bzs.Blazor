using System.Diagnostics.CodeAnalysis;
using Bzs.Blazor.Site.Client.Examples;
using Microsoft.AspNetCore.Components;

namespace Bzs.Blazor.Site.Client;

internal static partial class ReferenceDirectory
{
    internal static IReadOnlyList<ReferenceEntry> All { get; } =
    [
        .. Anchors(),
        .. Commands(),
        .. Dialogs(),
        .. Feedback(),
        .. Foundation(),
        .. Inputs(),
        .. EffectReferences(),
        .. Layout(),
        .. Materials(),
        .. Navigation(),
        .. Special(),
    ];

    private static readonly Dictionary<string, ReferenceEntry> BySlug =
        All.ToDictionary(entry => entry.Slug, StringComparer.OrdinalIgnoreCase);

    internal static ReferenceEntry? Find(string slug) => BySlug.GetValueOrDefault(slug);

    internal static bool TryGet(DemoCatalogDestination destination, [NotNullWhen(true)] out ReferenceEntry? entry)
    {
        entry = destination.Id.StartsWith("component-", StringComparison.Ordinal)
            ? Find(destination.Id["component-".Length..]) : null;
        return entry?.Destination == destination;
    }

    private static ReferenceEntry Entry<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)] TExample>(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties)] Type control,
        string slug, string folder, DemoCatalogDestination group, string related, ReferenceText label,
        ReferenceText setting, ReferenceText usage, ReferenceText parameters, ReferenceText keyboard)
        where TExample : ReferenceExample =>
        new(control, slug, folder, group, related, typeof(TExample).Name, alternate => builder =>
        {
            builder.OpenComponent<TExample>(0);
            builder.AddComponentParameter(1, nameof(ReferenceExample.Alternate), alternate);
            builder.CloseComponent();
        }, label, setting, usage, parameters, keyboard);
}
