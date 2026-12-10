using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// Composition of the catalogue (FR-101, FR-102): the store of its internal view in <c>foundry.decisions.directory</c>,
/// the lock that lets one replica project at a time, the projection and the reading of the catalogue.
/// </summary>
public static class CatalogueServices
{
    public static IServiceCollection AddFoundryCatalogue(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ICatalogueStoreGateway>(_ => new FileCatalogueStore(StoreServices.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(_ => new CatalogueProjectionLock(StoreServices.DecisionsDirectoryOf(configuration)));
        services.TryAddSingleton(new StalenessThreshold(TimeSpan.Zero));
        services.TryAddSingleton<ProjectCatalogueUseCase>();
        services.TryAddSingleton<ReadCatalogueUseCase>();
        return services;
    }
}
