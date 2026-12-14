namespace Foundry.Domain.Design;

/// <summary>
/// What follows the divergences of a team space (E2.6, E2.10, §14): its handling (the modes and the rule treatments its
/// <c>.foundry/config.yaml</c> sets) and the decisions its journal holds, the last one on each divergence standing.
/// Built from those plain values: the caller reads the settings and the journal and passes what it read; this value reads
/// nothing.
/// </summary>
public sealed record DivergenceFollowUps(DivergenceHandling Handling, DivergenceDecisions Decisions)
{
    /// <summary>What follows this divergence by the team's handling.</summary>
    public DivergenceFollowUp FollowUpOf(DivergenceSubject subject) => Decisions.FollowUp(subject, Handling);

    /// <summary>The decision standing on this divergence, none when nobody decided.</summary>
    public DivergenceDecided? DecidedOf(DivergenceSubject subject) => Decisions.On(subject);
}
