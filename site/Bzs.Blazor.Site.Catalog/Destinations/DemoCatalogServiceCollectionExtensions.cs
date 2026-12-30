using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bzs.Blazor.Site.Client;

/// <summary>Registers the services shared by every Demo Catalog host.</summary>
public static class DemoCatalogServiceCollectionExtensions
{
    public static IServiceCollection AddDemoCatalog(this IServiceCollection services, bool includesServerRenderModes = true)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddScoped<DemoDestinationLinks>();
        services.TryAddSingleton(new DemoCatalogHost(includesServerRenderModes));
        return services;
    }
}

// A full host can run an Auto page on WebAssembly. Runtime detection would
// incorrectly hide its server links after the client assembly is cached.
internal sealed record DemoCatalogHost(bool IncludesServerRenderModes);
