using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The catalogue of divergence rules at three levels (E2.11), the table of <c>diff.classifier v1</c> between a contract
/// and its traffic (PRD §8): a call that leaves what the contract requires or allows breaks it, at the error level; a
/// status it does not declare is a warning; a header or a body property it does not declare is information. A query
/// parameter it does not declare is the coverage's (E2.18, <c>TrafficCoverage</c>), never a divergence. In this order.
/// </summary>
public enum DivergenceRule
{
    RequiredFieldAbsent,
    ValueOutsideType,
    ValueOutsideEnum,
    ValueOutsideBounds,
    StatusNotDeclared,
    HeaderNotDeclared,
    FieldNotDeclared,
}

/// <summary>The table of the <see cref="DivergenceRule"/> catalogue: impact, level, written form, algorithm.</summary>
public static class DivergenceRuleExtensions
{
    /// <summary>The algorithm every divergence cites.</summary>
    public static AlgorithmReference Algorithm { get; } = new("diff.classifier", 1);

    public static DivergenceImpact Impact(this DivergenceRule rule) => rule switch
    {
        DivergenceRule.StatusNotDeclared or DivergenceRule.HeaderNotDeclared or DivergenceRule.FieldNotDeclared =>
            DivergenceImpact.NonBreaking,
        _ => DivergenceImpact.Breaking,
    };

    public static DivergenceLevel Level(this DivergenceRule rule) => rule switch
    {
        DivergenceRule.StatusNotDeclared => DivergenceLevel.Warning,
        DivergenceRule.HeaderNotDeclared or DivergenceRule.FieldNotDeclared => DivergenceLevel.Info,
        _ => DivergenceLevel.Error,
    };

    /// <summary>The rule as written: <c>required-field-absent</c>.</summary>
    public static string Identifier(this DivergenceRule rule) => string.Concat(rule.ToString()
        .Select((letter, index) => index > 0 && char.IsAsciiLetterUpper(letter) ? "-" + char.ToLowerInvariant(letter) : char.ToLowerInvariant(letter).ToString()));
}
