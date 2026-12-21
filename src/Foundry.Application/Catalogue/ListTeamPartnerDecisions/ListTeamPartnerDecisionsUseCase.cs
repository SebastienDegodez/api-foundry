using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ListTeamPartnerDecisionsQuery"/> (FR-601, §11 Isolation): for a member of the team space alone
/// (<see cref="IUserAuthorization.RequireTeamMember"/>; an identity of a partner company belongs to no team and is refused
/// first, <see cref="IUserAuthorization.RequireInternalUser"/>), the decisions of the journal of the openings about the APIs
/// the team owns in the catalogue the last pass kept, the most recent first; none before the first pass. An API of another
/// team, private or not, never shows in it. It changes nothing.
/// </summary>
public sealed class ListTeamPartnerDecisionsUseCase(
    IKeptCatalogueGateway catalogue, IPartnerCompanySettings companies, IKeptPartnerDecisionsGateway journal, IUserAuthorization authorization)
{
    public async Task<TeamPartnerDecisionsViewModel> HandleAsync(ListTeamPartnerDecisionsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        authorization.RequireTeamMember(query.TeamSpaceId);
        if (await catalogue.ReadAsync(cancellationToken) is not { } kept)
        {
            return new([]);
        }

        var owned = kept.Entries.OwnedBy(query.TeamSpaceId);
        var declared = companies.Companies();
        return new([.. (await journal.ReadAsync(cancellationToken)).About(owned).Select(decision => new TeamPartnerDecisionViewModel(
            decision.Api, decision.Trace.By.Name, decision.Trace.At, decision.Company.Value,
            declared.FirstOrDefault(company => company.Id == decision.Company)?.Name ?? decision.Company.Value, decision.Move.Kind))]);
    }
}
