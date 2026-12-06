namespace Foundry.Domain.Design;

/// <summary>The pattern a path takes once the decisions apply, and its status (E2.12).</summary>
public sealed record DecidedPattern(PathPattern Pattern, PatternStatus Status);
