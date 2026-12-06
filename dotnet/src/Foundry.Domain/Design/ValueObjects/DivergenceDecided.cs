namespace Foundry.Domain.Design;

/// <summary>
/// Domain event: a person decided who is right on a divergence, or ignored its rule for its API; appended to the team
/// space's divergence decisions journal (E2.10, E2.6, principle 1, §11 Audit).
/// </summary>
public sealed record DivergenceDecided(DivergenceVerdict Verdict, DivergenceStamp Stamp);
