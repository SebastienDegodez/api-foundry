using Foundry.Application.Shared;
using Foundry.Domain.Catalogue;

namespace Foundry.Application.Catalogue;

/// <summary>
/// Handles <see cref="AnswerPartnerProposalCommand"/> (FR-601, P6.1): the caller must manage the partners for a team that owns the
/// API, as for any opening (<see cref="OwnerTeamRight.ToManagePartners"/>); the company must be a partner now, else
/// <see cref="PartnerCompanyUnknownException"/>; and the opening must await an answer
/// (<see cref="PartnerCompanies.AdmitsAnswer"/>), which the journal asks as it records it, so that of two answers at once the second is
/// decided on the first. Confirmed, the usual opening is appended to the journal; dismissed, the dismissal
/// is, and the API stays closed. The same answer again traces nothing. The view of the company changes at the next pass of the
/// partner views, as for any opening (Q4).
/// </summary>
public sealed class AnswerPartnerProposalUseCase(
    IKeptCatalogueGateway catalogue, IPartnerCompaniesGateway companies, IPartnerDecisionJournalGateway journal, TimeProvider clock, IUserAuthorization authorization)
{
    public async Task HandleAsync(AnswerPartnerProposalCommand command, CancellationToken cancellationToken)
    {
        var (id, (api, named), confirmed, by) = command;
        var kept = await SeenCatalogue.ReadAsync(catalogue, authorization.TeamSpaces(), cancellationToken);
        _ = OwnerTeamRight.ToManagePartners(api, kept, authorization).DecidingTeam() ?? throw new PartnerOpeningReservedToOwnerTeamException(api);
        var known = await companies.ReadAsync(cancellationToken);
        var company = known.WithSlugOf(named.Value)?.Declared.Id ?? throw new PartnerCompanyUnknownException(named.Value);
        var answer = new PartnerMove(new PartnerOpening(api, company), confirmed ? PartnerDecisionKind.Opening : PartnerDecisionKind.Dismissal);
        var entry = kept!.Entries.Named(api)!;
        using WriteBudget budget = WriteBudget.After(WriteBudget.StoreWrite, cancellationToken);
        await journal.RecordAsync(
            id, new PartnerDecision(answer, new PartnerDecisionTrace(by, clock.GetUtcNow())), decided => known.AdmitsAnswer(answer, entry, decided), budget.Token);
    }
}
