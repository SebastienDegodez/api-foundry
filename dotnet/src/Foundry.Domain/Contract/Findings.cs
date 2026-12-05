using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The findings of one audit, in the order of the rules then of the contract (E1.9).</summary>
public sealed record Findings(ValueList<Finding> Values)
{
    public int Errors() => Count(RuleLevel.Error);

    public int Warnings() => Count(RuleLevel.Warning);

    /// <summary>The rules cited, once each, in order of first citation.</summary>
    public IReadOnlyList<RuleCitation> Citations() => [.. Values.Select(finding => finding.Citation).Distinct()];

    private int Count(RuleLevel level) => Values.Count(finding => finding.Level == level);
}
