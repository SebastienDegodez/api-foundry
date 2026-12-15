using Foundry.Domain.SharedKernel;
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
/// After the catalogue, the pass keeps the operations of each API it listed (FR-103), then sums the traffic counts of every replica
/// (FR-102, FR-103), even when the catalogue failed, then reads in Microcks the delivered examples of every team space (FR-104,
/// EP-001-S12), even when the others failed: each step runs whatever the steps before it did, and every failure of the pass is
/// thrown at its end, together.
/// </summary>
internal static class CatalogueComposition
{
    public const string Setting = "foundry.catalogue.projection-interval";

    public static IServiceCollection AddFoundryCatalogueProjection(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCatalogueModule(configuration);
        services.AddFoundryMicrocksReadings(configuration);
        services.AddHostedService(provider =>
        {
            var interval = ProposalPurgeComposition.IntervalOf(configuration, Setting);
            // Resolved once, here, when the projection is on: a missing service stops the start, not the first pass.
            Func<PassId, CancellationToken, Task> pass = interval > TimeSpan.Zero
                ? PassOf(
                    provider.GetRequiredService<ICatalogueProjectionLockGateway>(),
                    provider.GetRequiredService<ProjectCatalogueUseCase>(),
                    provider.GetRequiredService<ProjectApiExamplesUseCase>(),
                    provider.GetRequiredService<ProjectApiOperationsUseCase>(),
                    provider.GetRequiredService<SumTrafficCountsUseCase>(),
                    provider.GetRequiredService<ReadMicrocksExamplesUseCase>())
                : (_, _) => Task.CompletedTask;
            return new CatalogueProjection(pass, interval, provider.GetRequiredService<TimeProvider>(), provider.GetRequiredService<ILogger<CatalogueProjection>>());
        });
        return services;
    }

    private static Func<PassId, CancellationToken, Task> PassOf(ICatalogueProjectionLockGateway projection, ProjectCatalogueUseCase project, ProjectApiExamplesUseCase delivered,
        ProjectApiOperationsUseCase operations, SumTrafficCountsUseCase sum, ReadMicrocksExamplesUseCase examples)
    {
        // A failure of the catalogue (Microcks out of reach) does not keep the counts from being summed, nor the examples read;
        // the operations are kept only after a catalogue pass that succeeded.
        var steps = StepsOf(
            async (pass, stopping) =>
            {
                await project.HandleAsync(new ProjectCatalogueCommand(pass), stopping);
                await delivered.HandleAsync(new ProjectApiExamplesCommand(pass), stopping);
                await operations.HandleAsync(new ProjectApiOperationsCommand(pass), stopping);
            },
            async (pass, stopping) => await sum.HandleAsync(new SumTrafficCountsCommand(pass), stopping),
            async (pass, stopping) => await examples.HandleAsync(new ReadMicrocksExamplesCommand(pass), stopping));
        return (pass, stopping) => projection.AloneAsync(token => steps(pass, token), stopping);
    }

    /// <summary>
    /// These steps, run one after the other, each whatever the ones before it did; their failures, if any, are thrown at the
    /// end, together, in their order, as an <see cref="AggregateException"/>, so that none hides another. A stop of the host
    /// ends the pass at once.
    /// </summary>
    internal static Func<PassId, CancellationToken, Task> StepsOf(params Func<PassId, CancellationToken, Task>[] steps) => async (pass, stopping) =>
    {
        var failures = new List<Exception>();
        foreach (var step in steps)
        {
            try
            {
                await step(pass, stopping);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception failed) when (failed is not (OutOfMemoryException or AccessViolationException))
            {
                failures.Add(failed);
            }
        }

        if (failures.Count > 0)
        {
            throw new AggregateException(failures);
        }
    };
}
