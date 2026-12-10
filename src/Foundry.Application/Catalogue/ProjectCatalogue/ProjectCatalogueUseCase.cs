using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectCatalogueCommand"/>: reads every REST API Microcks imported with its owner (API ownership
/// rule) and its import date, and writes the internal view of the catalogue, one entry per API name, dated by the clock
/// of the pass. Microcks offers its REST services only (<see cref="IMicrocksContractsGateway"/>); when it does not
/// answer, the pass fails and writes nothing, so the last catalogue stays. Each entry kept is audited by
/// <see cref="AuditImportedContractUseCase"/> when its contract changed (EP-001-S03): the internal view keeps its dated
/// summary only.
/// </summary>
public sealed class ProjectCatalogueUseCase
{
    private readonly ApiOwnership ownership;
    private readonly AuditImportedContractUseCase audits;
    private readonly ICatalogueStoreGateway store;
    private readonly TimeProvider clock;

    public ProjectCatalogueUseCase(ApiOwnership ownership, AuditImportedContractUseCase audits, ICatalogueStoreGateway store, TimeProvider clock)
    {
        this.ownership = ownership;
        this.audits = audits;
        this.store = store;
        this.clock = clock;
    }

    public void Handle(ProjectCatalogueCommand command)
    {
        var entries = ownership.Imported().Select(owned =>
            new CatalogueEntry(new ServedApi(owned.Api, ApiProtocol.Rest), new ApiImport(owned.Owner, new ImportDate(owned.ImportedAt))));
        store.Write(InternalCatalogue.Of(entries, clock.GetUtcNow()));
    }
}
