namespace Foundry.Domain.Contract;

/// <summary>A rule as one finding cites it: the rule and the level it was reported at (E1.18).</summary>
public sealed record RuleCitation(RuleDescriptor Rule, RuleLevel Level);
