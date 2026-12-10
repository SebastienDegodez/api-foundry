using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST API Microcks imported with its owner (API ownership
/// rule) and its import date, and writes the internal view of the catalogue, one entry per API name, dated by the clock
/// of the pass. Microcks offers its REST services only (<see cref="IMicrocksContractsGateway"/>); when it does not
/// answer, the pass fails and writes nothing, so the last catalogue stays.
/// </summary>
public sealed class ProjectCatalogueUseCase(ApiOwnership ownership, ICatalogueStoreGateway store, TimeProvider clock)
{
    public void Handle(ProjectCatalogueCommand command)
    {
        var entries = ownership.Imported().Select(owned =>
            new CatalogueEntry(new ServedApi(owned.Api, ApiProtocol.Rest), new ApiImport(owned.Owner, new ImportDate(owned.ImportedAt))));
        store.Write(InternalCatalogue.Of(entries, clock.GetUtcNow()));
    }
}
