using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectPartnerCataloguesCommand"/> (FR-601, FR-101, NFR-07, Q4): writes, for each company the platform
/// declares, its view of the catalogue (<see cref="PartnerCatalogue.Project"/>): the APIs of the internal view the last pass
/// kept that the journal of the openings opens to it, each dated by that pass, but never an API private to its owner team
/// (A5.2), which exists for no one else; an empty view before the first pass. A
/// document per company, never the internal view filtered at the reading. Run at an interval of at most five minutes, so
/// that a decision reaches the « Portail partenaires » within five minutes (Q4).
/// </summary>
public sealed class ProjectPartnerCataloguesUseCase(
    IKeptCatalogueGateway catalogue, IKeptApiOperationsGateway operations, IKeptPartnerDecisionsGateway journal, IPartnerCompanySettings companies, IPartnerCatalogueStoreGateway store)
{
    public async Task HandleAsync(ProjectPartnerCataloguesCommand command, CancellationToken cancellationToken)
    {
        _ = operations;
        var declared = companies.Companies();
        if (declared.Count == 0)
        {
            return;
        }

        // A partner belongs to no team: an API private to its owner team (A5.2) exists for no partner, opened or not.
        var kept = await SeenCatalogue.ReadAsync(catalogue, [], cancellationToken);
        var decisions = await journal.ReadAsync(cancellationToken);
        foreach (var company in declared)
        {
            await store.WriteAsync(PartnerCatalogue.Project(company.Id, kept, decisions), cancellationToken);
        }
    }
}
