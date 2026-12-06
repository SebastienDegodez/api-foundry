namespace Foundry.Domain.Design;

/// <summary>
/// What a team's <c>.foundry/config.yaml</c> sets for its divergences (E2.6, E2.10, E2.13, PRD §10): the modes, the rule
/// treatments and the update mode.
/// </summary>
public sealed record DivergenceHandling(DivergenceModes Modes, DivergencePolicy Policy)
{
    /// <summary>What a team that sets nothing gets: alert then PR by hand (§14).</summary>
    public static DivergenceHandling Standard() => new(DivergenceModes.Standard(), DivergencePolicy.Standard());
}
