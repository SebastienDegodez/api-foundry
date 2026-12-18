using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiChangesQuery"/>: the comparisons of the API the last pass of the projection kept in the
/// internal view of the catalogue, the most recent first; « première version, rien à comparer », dated by its import, for
/// an API Microcks holds in one version and that no comparison names; for each comparison, the replay pull request of its
/// version (FR-302), and beside each operation the services seen calling it (FR-303); the date of the last verification of the page, « ancienne » beyond the staleness threshold (NFR-03).
/// Reading never reads Microcks nor the forge.
/// </summary>
public sealed class ReadApiChangesUseCase(IKeptCatalogueGateway store, IKeptApiOperationsGateway operations, StalenessThreshold threshold, TimeProvider clock)
{
    public async Task<ApiChangesViewModel> HandleAsync(ReadApiChangesQuery query, CancellationToken cancellationToken)
    {
        var catalogue = await store.ReadAsync(cancellationToken);
        var comparisons = (catalogue?.Comparisons ?? VersionComparisons.None).Of(query.Api);
        var entries = catalogue?.Entries ?? CatalogueEntries.None;
        var replays = catalogue?.Replays ?? VersionReplays.None;
        var verification = catalogue?.VerificationAt(clock.GetUtcNow()) ?? CatalogueVerification.None;
        var consumers = await ConsumersAsync(entries.Named(query.Api), cancellationToken);
        return new(comparisons.Select(comparison => VersionComparisonViewModel.Of(comparison).CalledBy(consumers) with { Replay = VersionReplayViewModel.Of(replays.Of(comparison)) }))
        {
            FirstVersion = !comparisons.Any() && entries.IsFirstVersion(query.Api),
            ImportedAt = entries.Named(query.Api)?.Import.Date.At,
            VerifiedAt = catalogue?.ProjectedAt,
            Stale = verification.IsStaleUnder(threshold),
        };
    }

    /// <summary>The services seen calling each operation in the traffic the last pass kept for the version in force (FR-303); none without it.</summary>
    private async Task<OperationConsumers> ConsumersAsync(CatalogueEntry? inForce, CancellationToken cancellationToken) =>
        inForce is not null && await operations.TrafficOfAsync(inForce.Api.Identity, cancellationToken) is { } traffic
            ? traffic.Consumers()
            : OperationConsumers.None;
}
