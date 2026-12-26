using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListPartnerCompaniesQuery"/> (FR-603, Q1, Q4): for an administrator of the instance alone, every partner
/// company, seeded or declared, by name, with its issuer, its administrator, the trace of its declaration and of its last
/// change, and how many APIs its people see, counted as the pass of the partner views does (<see cref="PartnerCatalogue.Project"/>), without those no team owns (A4.2);
/// then the journal of the decisions about them. What decides that count (the catalogue, the openings) may fail: the companies are
/// listed without it, so that one is withdrawn all the same.
/// </summary>
public sealed class ListPartnerCompaniesUseCase(
    IUserAuthorization authorization, IPartnerCompaniesGateway companies, IKeptCatalogueGateway catalogue, IKeptPartnerDecisionsGateway openings)
{
    public async Task<PartnerCompaniesViewModel> HandleAsync(ListPartnerCompaniesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var known = await companies.ReadAsync(cancellationToken);
        var seenBy = await CountAsync(cancellationToken);
        return new(
            [.. known.Select(company => PartnerCompanyViewModel.Of(known, company, seenBy(company.Declared.Id)))],
            [.. known.Journal.MostRecentFirst().Select(PartnerCompanyDecisionViewModel.Of)]);
    }

    /// <summary>How many APIs the people of a company see; none for every company when what decides it cannot be read.</summary>
    private async Task<Func<PartnerCompanyId, int?>> CountAsync(CancellationToken cancellationToken)
    {
        try
        {
            // A partner belongs to no team: an API private to its owner team (A5.2) is open to none.
            var kept = await SeenCatalogue.ReadAsync(catalogue, [], cancellationToken);
            var decided = await openings.ReadAsync(cancellationToken);
            var shown = ApisShownOutside.Of(kept);
            return company => PartnerCatalogue.Project(company, kept, decided).Showing(shown).Apis.Count;
        }
        catch (Exception unread) when (unread is not OutOfMemoryException && !cancellationToken.IsCancellationRequested)
        {
            return _ => null;
        }
    }
}
