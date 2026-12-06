using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>
/// Handles <see cref="ListDecisionsQuery"/>: the decisions the team space's journal holds, of the given proposal only when
/// one is given, most recent first, each with the delivery of its proposal once approved (E1.13). It reads the journal, not
/// the proposal: a proposal with no decision, or one Foundry no longer holds, has no entry (PRD §11 Audit).
/// </summary>
public sealed class ListDecisionsUseCase(IDecisionJournalGateway journal, IProposalRepository proposals)
{
    public DecisionHistoryViewModel Handle(ListDecisionsQuery query)
    {
        var entries = journal.Decisions(query.TeamSpaceId)
            .Where(decided => query.ProposalId is null || query.ProposalId == decided.Item.ProposalId)
            .Select(decided => Entry(query, decided))
            .Reverse();
        return new DecisionHistoryViewModel(new ValueList<DecisionEntry>(entries));
    }

    private DecisionEntry Entry(ListDecisionsQuery query, ProposalItemDecided decided) =>
        DecisionEntry.Of(decided, proposals.Find(decided.Item.ProposalId, query.TeamSpaceId)?.Delivery());
}
