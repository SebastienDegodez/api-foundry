namespace Foundry.Domain.Proposal;

/// <summary>An evolution and what its owner team decided of it; none while it is in review.</summary>
public sealed record EvolutionReview(EvolutionFile File, EvolutionDecision? Decision)
{
    public EvolutionState State => Decision?.Outcome.State ?? EvolutionState.InReview;
}
