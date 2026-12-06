using Foundry.Application.Shared.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using DomainProposal = Foundry.Domain.Proposal.Proposal;

namespace Foundry.Application.Proposal;

/// <summary>
/// A person's decision on one item, the way every decision command takes it (E1.13, E5.1): the proposal decides or
/// corrects the item, stamped with its reviewer and the time of the clock, the decision is appended to the team space's
/// journal, then the proposal is committed: a decision the journal could not keep is never committed (PRD §11 Audit). A
/// refused decision appends nothing.
/// </summary>
internal sealed class ItemDecisions(IProposalRepository proposals, IUnitOfWork unitOfWork, IDecisionJournalGateway journal, IDecisionClock clock)
{
    internal void Decide(ProposalId proposalId, TeamSpaceId teamSpaceId, ReviewItemKey key, Verdict verdict, Reviewer reviewer)
    {
        Take(proposalId, teamSpaceId, reviewer, (proposal, stamp) => proposal.Decide(key, new Ruling(verdict, stamp)));
    }

    /// <summary>Takes the decision the proposal answers for this stamp, then journals it.</summary>
    internal void Take(ProposalId proposalId, TeamSpaceId teamSpaceId, Reviewer reviewer,
        Func<DomainProposal, DecisionStamp, ProposalItemDecided> decision)
    {
        var proposal = proposals.Find(proposalId, teamSpaceId) ?? throw new ProposalNotFoundException(proposalId);
        ProposalItemDecided decided = decision(proposal, new DecisionStamp(reviewer, clock.Now()));
        journal.Record(teamSpaceId, decided);
        unitOfWork.Commit(proposal);
    }
}
