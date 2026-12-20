using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ProjectPartnerCataloguesCommand"/> (FR-601, FR-101, NFR-07, Q4): writes, for each company the platform
/// declares, its view of the catalogue (<see cref="PartnerCatalogue.Project"/>): the APIs of the internal view the last pass
/// kept that the journal of the openings opens to it, each dated by that pass; an empty view before the first pass. A
/// document per company, never the internal view filtered at the reading. Run at an interval of at most five minutes, so
/// that a decision reaches the « Portail partenaires » within five minutes (Q4).
/// </summary>
public sealed class ProjectPartnerCataloguesUseCase(
    IKeptCatalogueGateway catalogue, IKeptPartnerDecisionsGateway journal, IPartnerCompanySettings companies, IPartnerCatalogueStoreGateway store)
{
    public async Task HandleAsync(ProjectPartnerCataloguesCommand command, CancellationToken cancellationToken)
    {
        var declared = companies.Companies();
        if (declared.Count == 0)
        {
            return;
        }

        var kept = await catalogue.ReadAsync(cancellationToken);
        var decisions = await journal.ReadAsync(cancellationToken);
        foreach (var company in declared)
        {
            await store.WriteAsync(PartnerCatalogue.Project(company.Id, kept, decisions), cancellationToken);
        }
    }
}
