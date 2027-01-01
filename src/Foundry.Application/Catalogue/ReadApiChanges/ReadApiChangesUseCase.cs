using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadApiChangesQuery"/>: the comparisons of the API the last pass of the projection kept in the
/// internal view of the catalogue, the most recent first, and for a gRPC service those that brought it as the next version of another one; « première version, rien à comparer », dated by its import,
/// for an API Microcks holds in one version and that no comparison names; for each comparison, the replay pull request
/// of its version (FR-302) and, under each operation it sampled, its traffic samples, counts only (EP-003-S04), beside
/// each operation the services seen calling it (FR-303), and under each breaking change its migration guide as its
/// owner team published it, dated and « ancien » beyond the threshold, or « non publié » (FR-304); beside each operation
/// what the last replay test of its version found, counts only (EP-003-S05); the date of the last verification of the page,
/// « ancienne » beyond the staleness threshold, or when a replay test shown is older than it (NFR-03). Reading never reads Microcks nor the
/// forge. Asked since a version, it answers what came into force since instead, the comparisons a more recent one replaced
/// included, the oldest first (<see cref="ChangesSince"/>); refused with <see cref="ApiNotInCatalogueException"/> for an API the
/// person does not see or that has no version in force, and with <see cref="VersionNotKnownException"/> for a version that never was.
/// </summary>
public sealed class ReadApiChangesUseCase(IKeptCatalogueGateway store, IKeptApiOperationsGateway operations, IKeptMigrationGuideReviewsGateway reviews, CatalogueFreshness freshness, IUserAuthorization authorization)
{
    private readonly StalenessThreshold threshold = freshness.Threshold;

    public async Task<ApiChangesViewModel> HandleAsync(ReadApiChangesQuery query, CancellationToken cancellationToken)
    {
        var now = freshness.Clock.GetUtcNow();
        var catalogue = await SeenCatalogue.ReadAsync(store, authorization, cancellationToken);
        catalogue.RequireOwned(query.Api);
        var since = query.Since is { } asked ? SinceOf(catalogue, query.Api, asked) : null;
        IReadOnlyList<VersionComparison> comparisons = since?.Steps() ?? [.. (catalogue?.Comparisons ?? VersionComparisons.None).Telling(query.Api)];
        var entries = catalogue?.Entries ?? CatalogueEntries.None;
        var replays = catalogue?.Replays ?? VersionReplays.None;
        var verification = catalogue?.VerificationAt(now) ?? CatalogueVerification.None;
        var consumers = await InForceConsumers.OfAsync(operations, entries.Named(query.Api), cancellationToken);
        var published = await PublishedAsync(comparisons, cancellationToken);
        VersionComparisonViewModel Shown(VersionComparison comparison)
        {
            var guided = VersionComparisonViewModel.Of(comparison, change =>
                ChangeGuideViewModel.Of(published[comparison.Api()].PublishedOf(MigrationGuideId.Of(comparison, change)), threshold, now));
            var replay = replays.Of(comparison);
            return guided.CalledBy(consumers).SampledBy(replay).ReplayedBy(replay) with { Replay = VersionReplayViewModel.Of(replay) };
        }

        return new(comparisons.Select(Shown))
        {
            Since = since is null ? null : ChangesSinceViewModel.Of(since),
            FirstVersion = comparisons.Count == 0 && entries.IsFirstVersion(query.Api) && !entries.HoldFormerOf(query.Api),
            Events = entries.Named(query.Api)?.Api.ServesEvents() is true,
            GraphQl = entries.Named(query.Api)?.Api.ServesGraphQl() is true,
            Grpc = entries.Named(query.Api)?.Api.ServesGrpc() is true,
            ImportedAt = entries.Named(query.Api)?.Import.Date.At,
            VerifiedAt = catalogue?.ProjectedAt,
            Stale = verification.IsStaleUnder(threshold) || comparisons.Any(comparison => replays.Of(comparison)?.Test?.IsStaleAt(now, threshold) is true),
        };
    }

    /// <summary>The reviews of the guides of these comparisons, by the API compared: that of the page, or the former version of a gRPC service.</summary>
    private async Task<IReadOnlyDictionary<ApiName, MigrationGuideReviews>> PublishedAsync(IReadOnlyList<VersionComparison> comparisons, CancellationToken cancellationToken)
    {
        var published = new Dictionary<ApiName, MigrationGuideReviews>();
        foreach (var api in comparisons.Select(comparison => comparison.Api()).Distinct())
        {
            published[api] = await reviews.ReadAsync(api, cancellationToken);
        }

        return published;
    }

    private static ChangesSince SinceOf(InternalCatalogue? catalogue, ApiName api, string asked)
    {
        var history = catalogue?.HistoryFromFormerOf(api) ?? throw new ApiNotInCatalogueException(api);
        return history.Versions.Written(asked) is { } version
            ? history.Since(version)
            : throw new VersionNotKnownException(api, asked.Trim(), [.. history.Versions.Select(known => known.Value)]);
    }
}
