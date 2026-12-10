namespace Foundry.Application.Catalogue;

#pragma warning disable CS9113, CA1822 // Skeleton of DISTILL: DELIVER reads the store.
/// <summary>
/// Handles <see cref="ReadCatalogueQuery"/>: the internal view of the catalogue the last pass wrote; empty before the
/// first one. No team space is asked: the portal reads every API. Skeleton of DISTILL: the catalogue is empty yet.
/// </summary>
public sealed class ReadCatalogueUseCase(ICatalogueStoreGateway store)
{
    public CatalogueViewModel Handle(ReadCatalogueQuery query) => new([]);
}
#pragma warning restore CS9113, CA1822
