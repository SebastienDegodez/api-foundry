using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="DecidePartnerOpeningCommand"/> (FR-601, P6.1, Q1, Q2): the caller must manage the partners (« Partners: Manage », A2.2) for a team that owns the
/// API in the catalogue the last pass kept, else <see cref="PartnersManagementMissingException"/> for a member of that team and <see cref="PartnerOpeningReservedToOwnerTeamException"/> for anyone else (an identity of a
/// partner company belongs to no team); the company must be one the platform declares, else
/// <see cref="PartnerCompanyUnknownException"/>; the journal decides (<see cref="PartnerDecisions.Decide"/>): opening an API
/// already open, or closing one that is not, traces nothing; otherwise one entry is appended, naming the caller, dated by the
/// clock. The view of the company changes at the next pass of the projection of the partner views, within five minutes (Q4).
/// </summary>
public sealed class DecidePartnerOpeningUseCase(
    IKeptCatalogueGateway catalogue, IPartnerCompaniesGateway companies, IPartnerDecisionJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(DecidePartnerOpeningCommand command, CancellationToken cancellationToken)
    {
        var (id, move, by) = command;
        var api = move.Opening.Api;
        var kept = await catalogue.ReadAsync(cancellationToken);
        _ = OwnerTeamRight.ToManagePartners(api, kept, authorization).DecidingTeam() ?? throw new PartnerOpeningReservedToOwnerTeamException(api);
        if ((await companies.ReadAsync(cancellationToken)).Find(move.Opening.Company) is null)
        {
            throw new PartnerCompanyUnknownException(move.Opening.Company.Value);
        }

        var decisions = await journal.ReadAsync(cancellationToken);
        if (decisions.Decide(move, new PartnerDecisionTrace(by, clock.GetUtcNow())) is not { } decision)
        {
            return;
        }

        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(id, decision, budget.Token);
    }
}
