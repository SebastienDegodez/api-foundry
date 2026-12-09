namespace Foundry.Domain.Proposal;

/// <summary>The object of a decision: an item of a proposal (E1.13).</summary>
public sealed record DecidedItem(ProposalId ProposalId, ReviewItemKey Key)
{
    internal bool Of(ProposalId proposal)
    {
        return ProposalId == proposal;
    }
}
