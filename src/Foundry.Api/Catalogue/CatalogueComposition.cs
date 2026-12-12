using Foundry.Api.Proposals;
using Foundry.Application.Catalogue;
using Foundry.Application.Design;
using Foundry.Application.Proposal;
using Foundry.Infrastructure.Catalogue;
using Foundry.Infrastructure.Proposal;

namespace Foundry.Api.Catalogue;

/// <summary>
/// Composition root of the catalogue of the portal (FR-101, FR-102): its store and use cases, and its projection, run by
/// <see cref="CatalogueProjection"/> at start then every <c>foundry.catalogue.projection-interval</c>
/// (<c>FOUNDRY_CATALOGUE_PROJECTION_INTERVAL</c>): ISO-8601 (<c>PT10M</c>, the default) or <c>hh:mm:ss</c>; zero or
/// negative, as <c>PT0S</c>, switches the projection off. Each pass runs under the projection lock: one replica at a time.
/// After the catalogue, the pass sums the traffic counts of every replica (FR-102, FR-103), even when the catalogue failed,
/// then reads in Microcks the delivered examples of every team space (FR-104, EP-001-S12), even when the others failed.
/// </summary>
internal static class CatalogueComposition
{
    public const string Setting = "foundry.catalogue.projection-interval";

    public static IServiceCollection AddFoundryCatalogueProjection(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddFoundryCatalogue(configuration);
        services.AddFoundryMicrocksReadings(configuration);
        services.AddHostedService(provider =>
        {
            var interval = ProposalPurgeComposition.IntervalOf(configuration, Setting);
            // Resolved once, here, when the projection is on: a missing service stops the start, not the first pass.
            Action pass = interval > TimeSpan.Zero
                ? PassOf(
                    provider.GetRequiredService<CatalogueProjectionLock>(),
                    provider.GetRequiredService<ProjectCatalogueUseCase>(),
                    provider.GetRequiredService<SumTrafficCountsUseCase>(),
                    provider.GetRequiredService<ReadMicrocksExamplesUseCase>())
                : () => { };
            return new CatalogueProjection(pass, interval, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<CatalogueProjection>>());
        });
        return services;
    }

    private static Action PassOf(CatalogueProjectionLock projection, ProjectCatalogueUseCase project, SumTrafficCountsUseCase sum, ReadMicrocksExamplesUseCase examples) =>
        () => projection.Alone(() =>
        {
            // A failure of the catalogue (Microcks out of reach) does not keep the counts from being summed.
            try
            {
                project.Handle(new ProjectCatalogueCommand());
            }
            finally
            {
                try
                {
                    sum.Handle(new SumTrafficCountsCommand());
                }
                finally
                {
                    examples.Handle(new ReadMicrocksExamplesCommand());
                }
            }
        });
}
