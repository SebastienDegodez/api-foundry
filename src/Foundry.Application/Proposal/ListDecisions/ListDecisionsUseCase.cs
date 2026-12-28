using Foundry.Application.Shared;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListDecisionsQuery"/>: the decisions the team space's journal holds, of the given proposal only when
/// one is given, most recent first, each with the delivery of its proposal once approved (E1.13). It reads the journal, not
/// the proposal: a proposal with no decision, or one Foundry no longer holds, has no entry (PRD §11 Audit).
/// Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).
/// </summary>
public sealed class ListDecisionsUseCase(IKeptDecisionsGateway journal, IProposalRepository proposals, IUserAuthorization user)
{
    public async Task<DecisionHistoryViewModel> HandleAsync(ListDecisionsQuery query, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(query.TeamSpaceId);
        List<DecisionEntry> entries = [];
        foreach (var decided in (await journal.DecisionsAsync(query.TeamSpaceId, cancellationToken))
                     .Where(decided => query.ProposalId is null || query.ProposalId == decided.Item.ProposalId))
        {
            entries.Add(await EntryAsync(query, decided, cancellationToken));
        }

        entries.Reverse();
        return new DecisionHistoryViewModel(new ValueList<DecisionEntry>(entries));
    }

    private async Task<DecisionEntry> EntryAsync(ListDecisionsQuery query, ProposalItemDecided decided, CancellationToken cancellationToken) =>
        DecisionEntry.Of(decided, (await proposals.FindAsync(decided.Item.ProposalId, query.TeamSpaceId, cancellationToken))?.Delivery());
}
