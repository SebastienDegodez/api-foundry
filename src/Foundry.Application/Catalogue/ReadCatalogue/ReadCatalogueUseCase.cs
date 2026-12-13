using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadCatalogueQuery"/>: the internal view of the catalogue the last pass wrote, the entries its
/// filter keeps, dated by that pass as seen at the clock of the instance and stale beyond the staleness threshold of the
/// instance; empty, undated and never stale before the first one; and the « Changements récents » panel, every comparison
/// kept, the most recent first, whatever the filter (FR-301). No team space is asked: the portal reads every API, each
/// with the dated summary of its audit, the only part of the audit the internal view keeps (EP-001-S03), and its contract /
/// traffic divergences as the pass counted them, aged at the clock of the instance; the state chosen, when there is one,
/// keeps only the entries in that state, on top of the filter (EP-001-S10). Reading never reads Microcks nor the traffic.
/// </summary>
public sealed class ReadCatalogueUseCase
{
    private readonly ICatalogueStoreGateway store;
    private readonly StalenessThreshold threshold;
    private readonly TimeProvider clock;

    public ReadCatalogueUseCase(ICatalogueStoreGateway store, StalenessThreshold threshold, TimeProvider clock)
    {
        this.store = store;
        this.threshold = threshold;
        this.clock = clock;
    }

    public CatalogueViewModel Handle(ReadCatalogueQuery query)
    {
        var catalogue = store.Read();
        var now = clock.GetUtcNow();
        var verification = catalogue?.VerificationAt(now) ?? CatalogueVerification.None;
        var filtered = (catalogue?.Entries ?? CatalogueEntries.None).KeptBy(query.Filter);
        return new((query.State is { } state ? filtered.KeptIn(state) : filtered).Select(entry => new CatalogueApiViewModel(
            entry.Api.Identity, entry.Import.Owner, entry.Api.Protocol.Name, entry.Import.Date.At, CatalogueAuditViewModel.Of(entry.Audit),
            CatalogueDivergencesViewModel.Of(entry.Divergences, now))))
        {
            VerifiedAt = verification.At,
            Age = verification.Age,
            Stale = verification.IsStaleUnder(threshold),
            Protocols = ApiProtocols.Known,
            RecentChanges = [.. (catalogue?.Comparisons ?? VersionComparisons.None).Select(RecentChangeViewModel.Of)],
        };
    }
}
