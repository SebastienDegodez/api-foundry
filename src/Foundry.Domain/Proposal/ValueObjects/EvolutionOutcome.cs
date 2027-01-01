namespace Foundry.Domain.Proposal;

/// <summary>What a decision made of an evolution: the pull request it opened, or none and the reason of the rejection.</summary>
public sealed record EvolutionOutcome(PullRequestAddress? PullRequest, DecisionReason Reason)
{
    public EvolutionState State => PullRequest is null ? EvolutionState.Rejected : EvolutionState.PullRequestOpened;
}
