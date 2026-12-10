using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadCatalogueQuery"/>: the internal view of the catalogue the last pass wrote; empty before the
/// first one. No team space is asked: the portal reads every API. Reading never reads Microcks.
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

    public CatalogueViewModel Handle(ReadCatalogueQuery query) =>
        new((store.Read()?.Entries ?? CatalogueEntries.None).Select(entry => new CatalogueApiViewModel(
            entry.Api.Identity, entry.Import.Owner, entry.Api.Protocol.Name, entry.Import.Date.At)));
}
