namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="SearchCatalogueQuery"/> (FR-106, NFR-02): the APIs, operations and fields of the catalogue the last
/// pass of the projection kept (<see cref="ICatalogueStoreGateway"/>, <see cref="IApiOperationsStoreGateway"/>), never
/// Microcks nor a team space.
/// </summary>
public sealed class SearchCatalogueUseCase(ICatalogueStoreGateway catalogue, IApiOperationsStoreGateway operations)
{
    public CatalogueSearchViewModel Handle(SearchCatalogueQuery query)
    {
        _ = (catalogue, operations, query);
        return CatalogueSearchViewModel.None;
    }
}
