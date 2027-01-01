using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>
/// Aggregate root: an evolution of the contract of an API that an agent proposes to the team that owns it (FR-204), in review until a person of
/// that team accepts or rejects it, once. It changes nothing by itself: neither the contract nor the repository that holds it.
/// </summary>
public sealed class ContractEvolution(EvolutionId id, EvolutionReview review)
{
    private EvolutionReview review = review;

    public static ContractEvolution Propose(EvolutionId id, FiledEvolution filed, EvolutionSubject subject) => new(id, new(new(filed, subject), null));

    public EvolutionId Id { get; } = id;

    public EvolutionState State => review.State;

    public bool IsProposedBy(TeamSpaceId space) => review.File.Filed.Author.Space == space;

    public EvolutionFile File() => review.File;

    public EvolutionDecision? Decision() => review.Decision;

    /// <summary>The owner team accepts it: this pull request carries it to the repository of the contract.</summary>
    public void Accept(DecidingTeam by, PullRequestAddress pullRequest) => Decide(new(by, new(pullRequest, DecisionReason.None())));

    /// <summary>The owner team rejects it, with a reason or none, which it keeps to itself.</summary>
    public void Reject(DecidingTeam by, DecisionReason reason) => Decide(new(by, new(null, reason)));

    /// <summary>Refuses, with <see cref="EvolutionAlreadyDecidedException"/>, one that is no longer in review.</summary>
    public void RequireInReview()
    {
        if (State != EvolutionState.InReview)
        {
            throw new EvolutionAlreadyDecidedException(review.File.Subject.Api.Name);
        }
    }

    private void Decide(EvolutionDecision decision)
    {
        RequireInReview();
        review = review with { Decision = decision };
    }
}
