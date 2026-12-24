using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListPartnerCompaniesQuery"/> (FR-603, Q1, Q4): for an administrator of the instance alone, every partner
/// company, seeded or declared, by name, with its issuer, its administrator, the trace of its declaration and of its last
/// change, and how many APIs its people see, counted as the pass of the partner views does (<see cref="PartnerCatalogue.Project"/>);
/// then the journal of the decisions about them.
/// </summary>
public sealed class ListPartnerCompaniesUseCase(
    IUserAuthorization authorization, IPartnerCompaniesGateway companies, IKeptCatalogueGateway catalogue, IKeptPartnerDecisionsGateway openings)
{
    public async Task<PartnerCompaniesViewModel> HandleAsync(ListPartnerCompaniesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var known = await companies.ReadAsync(cancellationToken);
        // A partner belongs to no team: an API private to its owner team (A5.2) is open to none.
        var kept = await SeenCatalogue.ReadAsync(catalogue, [], cancellationToken);
        var decided = await openings.ReadAsync(cancellationToken);
        return new(
            [.. known.Select(company => PartnerCompanyViewModel.Of(known, company, PartnerCatalogue.Project(company.Declared.Id, kept, decided).Apis.Count))],
            [.. known.Journal.MostRecentFirst().Select(PartnerCompanyDecisionViewModel.Of)]);
    }
}
