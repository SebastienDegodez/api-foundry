namespace Foundry.Domain.Catalogue;

/// <summary>A comparison once made (FR-301): what it compared and what it found.</summary>
public sealed record ComparisonOutcome(ComparisonBasis Basis, ComparisonFindings Findings)
{
    internal ComparisonState State() => Findings.State;

    internal ComparisonPrint Print() => Basis.Print;

    internal ComparisonOutcome MergedOn(DateTimeOffset mergedAt) => this with { Findings = Findings.MergedOn(mergedAt) };
}
