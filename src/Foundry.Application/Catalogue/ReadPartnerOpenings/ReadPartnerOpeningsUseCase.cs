using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerOpeningsQuery"/> (FR-601, Q1): for an internal person alone
/// (<see cref="IUserAuthorization.RequireInternalUser"/>), each company the platform declares and whether the journal opens
/// the API to it, the decisions about the API, the most recent first, and whether the caller belongs to a team that owns it
/// in the catalogue the last pass kept, the one condition to open or close it.
/// </summary>
public sealed class ReadPartnerOpeningsUseCase(
    IKeptCatalogueGateway catalogue, IPartnerCompanySettings companies, IKeptPartnerDecisionsGateway journal, IUserAuthorization authorization)
{
    public async Task<PartnerOpeningsViewModel> HandleAsync(ReadPartnerOpeningsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var api = query.Api;
        var kept = await catalogue.ReadAsync(cancellationToken);
        var decisions = await journal.ReadAsync(cancellationToken);
        var declared = companies.Companies();
        return new(api, kept?.OwnerTeamOf(api, authorization.TeamSpaces()) is not null,
            [.. declared.Select(company => new PartnerCompanyOpeningViewModel(company.Id.Value, company.Name, decisions.IsOpen(new PartnerOpening(api, company.Id))))])
        {
            Decisions = [.. decisions.About(api).Select(decision => new PartnerDecisionViewModel(
                decision.Trace.By.Name, decision.Trace.At, decision.Company.Value,
                declared.FirstOrDefault(company => company.Id == decision.Company)?.Name ?? decision.Company.Value, decision.Move.Kind))],
        };
    }
}
