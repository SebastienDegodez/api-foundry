using Foundry.Api.Proposals;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Infrastructure.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// Composition root of the catalogue of the portal (FR-101, FR-102): its store and use cases, and its projection, run by
/// <see cref="CatalogueProjection"/> at start then every <c>foundry.catalogue.projection-interval</c>
/// (<c>FOUNDRY_CATALOGUE_PROJECTION_INTERVAL</c>): ISO-8601 (<c>PT10M</c>, the default) or <c>hh:mm:ss</c>; zero or
/// negative, as <c>PT0S</c>, switches the projection off. Each pass runs under the projection lock: one replica at a time.
/// After the catalogue, the pass keeps the operations of each API it listed (FR-103); then it sums the traffic counts of every replica (FR-102, FR-103), even when the catalogue failed.
/// </summary>
internal static class CatalogueComposition
{
    public const string Setting = "foundry.catalogue.projection-interval";

    public static IServiceCollection AddFoundryCatalogueProjection(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFoundryCatalogue(configuration);
        services.AddHostedService(provider =>
        {
            var interval = ProposalPurgeComposition.IntervalOf(configuration, Setting);
            // Resolved once, here, when the projection is on: a missing service stops the start, not the first pass.
            Action pass = interval > TimeSpan.Zero
                ? PassOf(
                    provider.GetRequiredService<CatalogueProjectionLock>(),
                    provider.GetRequiredService<ProjectCatalogueUseCase>(),
                    provider.GetRequiredService<ProjectApiOperationsUseCase>(),
                    provider.GetRequiredService<SumTrafficCountsUseCase>())
                : () => { };
            return new CatalogueProjection(pass, interval, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<CatalogueProjection>>());
        });
        return services;
    }

    private static Action PassOf(CatalogueProjectionLock projection, ProjectCatalogueUseCase project, ProjectApiOperationsUseCase operations, SumTrafficCountsUseCase sum) =>
        () => projection.Alone(() =>
        {
            // A failure of the catalogue (Microcks out of reach) does not keep the counts from being summed.
            try
            {
                project.Handle(new ProjectCatalogueCommand());
                operations.Handle(new ProjectApiOperationsCommand());
            }
            finally
            {
                sum.Handle(new SumTrafficCountsCommand());
            }
        });
}
