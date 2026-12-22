using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="ReadPartnerOpeningsQuery"/> (FR-601, Q1): for an internal person alone
/// (<see cref="IUserAuthorization.RequireInternalUser"/>), each company the platform declares and whether the journal opens
/// the API to it, the decisions about the API, the most recent first, and whether the caller belongs to a team that owns it
/// in the catalogue the last pass kept, the one condition to open or close it. An API the caller does not see in that
/// catalogue, private to another team (A5.2) or absent from it, answers as one that does not exist: no opening, no decision.
/// </summary>
public sealed class ReadPartnerOpeningsUseCase(
    IKeptCatalogueGateway catalogue, IPartnerCompaniesGateway companies, IKeptPartnerDecisionsGateway journal, IUserAuthorization authorization)
{
    public async Task<PartnerOpeningsViewModel> HandleAsync(ReadPartnerOpeningsQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireInternalUser();
        var api = query.Api;
        var teams = authorization.TeamSpaces();
        var seen = await SeenCatalogue.ReadAsync(catalogue, teams, cancellationToken);
        // An API the caller does not see, private to another team (A5.2) or absent, has neither opening nor decision for them.
        var decisions = seen?.Entries.Holds(api) == true ? await journal.ReadAsync(cancellationToken) : PartnerDecisions.None;
        var declared = await companies.ReadAsync(cancellationToken);
        return new(api, seen?.OwnerTeamOf(api, teams) is not null,
            [.. declared.Select(declaration => declaration.Declared.Company).Select(company => new PartnerCompanyOpeningViewModel(company.Id.Value, company.Name, decisions.IsOpen(new PartnerOpening(api, company.Id))))])
        {
            Decisions = [.. decisions.About(api).Select(decision => new PartnerDecisionViewModel(
                decision.Trace.By.Name, decision.Trace.At, decision.Company.Value,
                declared.NameOf(decision.Company), decision.Move.Kind))],
        };
    }
}
