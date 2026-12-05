using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The catalogue of divergence rules at three levels (E2.11), the table of <c>diff.classifier v1</c> between a contract and
/// its traffic (PRD §8): a call that leaves what the contract requires or allows breaks it, at the error level; a status it
/// does not declare is a warning; a header or a body property it does not declare is information. A query parameter it does
/// not declare is the coverage's (E2.18, <c>TrafficCoverage</c>), never a divergence. In this order.
/// </summary>
public sealed class DivergenceRule
{
    private readonly string identifier;
    private readonly Severity severity;

    private DivergenceRule(string identifier, DivergenceImpact impact, DivergenceLevel level)
    {
        this.identifier = identifier;
        severity = new Severity(impact, level);
    }

    /// <summary>The algorithm every divergence cites.</summary>
    public static AlgorithmReference Algorithm { get; } = new("diff.classifier", 1);

    public static DivergenceRule RequiredFieldAbsent { get; } = new("required-field-absent", DivergenceImpact.Breaking, DivergenceLevel.Error);

    public static DivergenceRule ValueOutsideType { get; } = new("value-outside-type", DivergenceImpact.Breaking, DivergenceLevel.Error);

    public static DivergenceRule ValueOutsideEnum { get; } = new("value-outside-enum", DivergenceImpact.Breaking, DivergenceLevel.Error);

    public static DivergenceRule ValueOutsideBounds { get; } = new("value-outside-bounds", DivergenceImpact.Breaking, DivergenceLevel.Error);

    public static DivergenceRule StatusNotDeclared { get; } = new("status-not-declared", DivergenceImpact.NonBreaking, DivergenceLevel.Warning);

    public static DivergenceRule HeaderNotDeclared { get; } = new("header-not-declared", DivergenceImpact.NonBreaking, DivergenceLevel.Info);

    public static DivergenceRule FieldNotDeclared { get; } = new("field-not-declared", DivergenceImpact.NonBreaking, DivergenceLevel.Info);

    /// <summary>Every rule, in the order of the catalogue.</summary>
    public static IReadOnlyList<DivergenceRule> Values { get; } =
        [RequiredFieldAbsent, ValueOutsideType, ValueOutsideEnum, ValueOutsideBounds, StatusNotDeclared, HeaderNotDeclared, FieldNotDeclared];

    public DivergenceImpact Impact => severity.Impact;

    public DivergenceLevel Level => severity.Level;

    /// <summary>The rule as written: <c>required-field-absent</c>.</summary>
    public string Identifier() => identifier;

    /// <summary>What a rule does to the consumers of the contract, and how loudly it says so.</summary>
    private sealed record Severity(DivergenceImpact Impact, DivergenceLevel Level);
}
