namespace Foundry.Domain.Design;

/// <summary>
/// Domain event: a person confirmed or corrected a path pattern; appended to the team space's path decisions journal
/// (E2.12, §11 Audit).
/// </summary>
public sealed record PathPatternDecided(IPathDecision Decision, PathDecisionStamp Stamp);
