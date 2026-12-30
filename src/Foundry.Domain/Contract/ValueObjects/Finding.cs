namespace Foundry.Domain.Contract;

/// <summary>One thing an audit found in a contract: the rule cited, at its level, and what it observed (E1.9).</summary>
public sealed record Finding(RuleCitation Citation, Observation Observation)
{
    public RuleLevel Level => Citation.Level;

    public FindingType Type => Citation.Rule.Family.Type;
}
