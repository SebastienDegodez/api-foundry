using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Proposal;

/// <summary>The decision of the owner team on an evolution (FR-204).</summary>
public sealed record EvolutionDecision(DecidingTeam By, EvolutionOutcome Outcome)
{
    /// <summary>The decision as a team space reads it: the reason stays with the one that wrote it, even once the API belongs to another (NFR-02).</summary>
    public EvolutionDecision AsReadBy(TeamSpaceId reader) => By.Space == reader ? this : this with { Outcome = Outcome with { Reason = DecisionReason.None() } };
}
