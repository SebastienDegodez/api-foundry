namespace Foundry.Domain.Proposal;

/// <summary>Where an evolution stands: its owner team has not decided yet, accepted it, which opened the pull request of the contract, or rejected it.</summary>
public enum EvolutionState
{
    InReview,
    PullRequestOpened,
    Rejected,
}
