using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiChangesQuery"/>: the comparisons of the API the last pass of the projection kept in the
/// internal view of the catalogue, the most recent first; « première version, rien à comparer », dated by its import,
/// for an API Microcks holds in one version and that no comparison names; for each comparison, the replay pull request
/// of its version (FR-302) and, under each operation it sampled, its traffic samples, counts only (EP-003-S04), beside
/// each operation the services seen calling it (FR-303), and under each breaking change its migration guide as its
/// owner team published it, dated and « ancien » beyond the threshold, or « non publié » (FR-304); beside each operation
/// what the last replay test of its version found, counts only (EP-003-S05); the date of the last verification of the page,
/// « ancienne » beyond the staleness threshold, or when a replay test shown is older than it (NFR-03). Reading never reads Microcks nor the
/// forge.
/// </summary>
public sealed class ReadApiChangesUseCase(IKeptCatalogueGateway store, IKeptApiOperationsGateway operations, IKeptMigrationGuideReviewsGateway reviews, CatalogueFreshness freshness, IUserAuthorization authorization)
{
    private readonly StalenessThreshold threshold = freshness.Threshold;

    public async Task<ApiChangesViewModel> HandleAsync(ReadApiChangesQuery query, CancellationToken cancellationToken)
    {
        var now = freshness.Clock.GetUtcNow();
        var catalogue = await SeenCatalogue.ReadAsync(store, authorization.TeamSpaces(), cancellationToken);
        var comparisons = (catalogue?.Comparisons ?? VersionComparisons.None).Of(query.Api);
        var entries = catalogue?.Entries ?? CatalogueEntries.None;
        var replays = catalogue?.Replays ?? VersionReplays.None;
        var verification = catalogue?.VerificationAt(now) ?? CatalogueVerification.None;
        var consumers = await InForceConsumers.OfAsync(operations, entries.Named(query.Api), cancellationToken);
        var published = await reviews.ReadAsync(query.Api, cancellationToken);
        VersionComparisonViewModel Shown(VersionComparison comparison)
        {
            var guided = VersionComparisonViewModel.Of(comparison, change =>
                ChangeGuideViewModel.Of(published.PublishedOf(MigrationGuideId.Of(comparison, change)), threshold, now));
            var replay = replays.Of(comparison);
            return guided.CalledBy(consumers).SampledBy(replay).ReplayedBy(replay) with { Replay = VersionReplayViewModel.Of(replay) };
        }

        return new(comparisons.Select(Shown))
        {
            FirstVersion = !comparisons.Any() && entries.IsFirstVersion(query.Api),
            ImportedAt = entries.Named(query.Api)?.Import.Date.At,
            VerifiedAt = catalogue?.ProjectedAt,
            Stale = verification.IsStaleUnder(threshold) || comparisons.Any(comparison => replays.Of(comparison)?.Test?.IsStaleAt(now, threshold) is true),
        };
    }
}
