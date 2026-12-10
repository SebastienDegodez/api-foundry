using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;

namespace Foundry.Api.Catalogue;

/// <summary>
/// The catalogue of the portal (FR-101, FR-102): <c>GET /api/portal/catalogue</c>, signed in, no team space asked. It
/// reads what the last pass of the projection kept, never Microcks.
/// </summary>
internal static class CatalogueEndpoints
{
    public static RouteGroupBuilder MapCatalogue(this RouteGroupBuilder api)
    {
        api.MapGet("/portal/catalogue", (ReadCatalogueUseCase read) => CatalogueView.Of(read.Handle(new ReadCatalogueQuery(new CatalogueFilter(CatalogueScope.All, null)))));
        return api;
    }
}
