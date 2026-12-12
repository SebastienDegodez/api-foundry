using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadCatalogueQuery"/>: the internal view of the catalogue the last pass wrote, the entries its
/// filter keeps, dated by that pass as seen at the clock of the instance and stale beyond the staleness threshold of the
/// instance; empty, undated and never stale before the first one. No team space is asked: the portal reads every API, each with the dated summary of
/// its audit, the only part of the audit the internal view keeps (EP-001-S03). Reading never reads Microcks.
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
        var verification = catalogue?.VerificationAt(clock.GetUtcNow()) ?? CatalogueVerification.None;
        return new((catalogue?.Entries ?? CatalogueEntries.None).KeptBy(query.Filter).Select(entry => new CatalogueApiViewModel(
            entry.Api.Identity, entry.Import.Owner, entry.Api.Protocol.Name, entry.Import.Date.At, CatalogueAuditViewModel.Of(entry.Audit))))
        {
            VerifiedAt = verification.At,
            Age = verification.Age,
            Stale = verification.IsStaleUnder(threshold),
            Protocols = ApiProtocols.Known,
        };
    }
}
