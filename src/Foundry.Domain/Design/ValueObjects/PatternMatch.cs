namespace Foundry.Domain.Design;

/// <summary>
/// What the step patterns made of a step: the step matched by the first pattern that matches it whole, if any, and how
/// many matches were abandoned on the way because they ran past their time limit.
/// </summary>
public sealed record PatternMatch(MatchedStep? Step, int Abandoned);
