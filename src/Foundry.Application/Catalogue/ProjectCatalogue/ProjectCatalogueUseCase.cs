using Foundry.Application.Shared.Design;

namespace Foundry.Application.Catalogue;

#pragma warning disable CS9113, CA1822 // Skeleton of DISTILL: DELIVER reads the ownership, the store and the clock.
/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST API Microcks imported with its owner (API ownership
/// rule) and its import date, and writes the internal view of the catalogue, one entry per API name. Skeleton of
/// DISTILL: the pass writes nothing yet.
/// </summary>
public sealed class ProjectCatalogueUseCase(ApiOwnership ownership, ICatalogueStoreGateway store, TimeProvider clock)
{
    public void Handle(ProjectCatalogueCommand command)
    {
    }
}
#pragma warning restore CS9113, CA1822
