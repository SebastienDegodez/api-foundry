using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The evolutions already proposed for an API, in review or decided, where a new one comes.</summary>
public sealed record EvolutionsInReview(ApiName Api, ValueList<ContractEvolution> Evolutions)
{
    /// <summary>The evolutions of one API a team space may have in review at once: its owner team reads them one by one.</summary>
    public const int Most = 20;

    public bool Hold(EvolutionId id) => Evolutions.Any(evolution => evolution.Id == id);

    /// <summary>Refuses, with <see cref="TooManyEvolutionsInReviewException"/>, one more evolution of a team space that has <see cref="Most"/> of them.</summary>
    public void RequireRoomFor(TeamSpaceId space)
    {
        if (Evolutions.Count(evolution => evolution.State == EvolutionState.InReview && evolution.IsProposedBy(space)) >= Most)
        {
            throw new TooManyEvolutionsInReviewException(Api);
        }
    }
}
