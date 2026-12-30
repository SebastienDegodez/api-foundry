using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Contract;

/// <summary>The findings of an audit, in the order of the rules then of the contract (E1.9).</summary>
public sealed record Findings(ValueList<Finding> Values)
{
    /// <summary>The findings of several audits together, one audit after the other.</summary>
    public static Findings OfAll(IEnumerable<Findings> audits) => new(audits.SelectMany(audit => audit.Values).ToValueList());

    public int Errors() => Count(RuleLevel.Error);

    public int Warnings() => Count(RuleLevel.Warning);

    /// <summary>The rules cited, once each, in order of first citation.</summary>
    public IReadOnlyList<RuleCitation> Citations() => [.. Values.Select(finding => finding.Citation).Distinct()];

    /// <summary>These findings by type, in the order types are shown, without a type that has none.</summary>
    public IReadOnlyList<TypeTally> ByType() =>
        [.. FindingType.All.Select(type => new TypeTally(type, Of(type))).Where(tally => tally.Findings.Values.Count > 0)];

    private Findings Of(FindingType type) => new(Values.Where(finding => finding.Type == type).ToValueList());

    private int Count(RuleLevel level) => Values.Count(finding => finding.Level == level);
}
