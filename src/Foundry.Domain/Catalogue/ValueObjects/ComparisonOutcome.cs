namespace Foundry.Domain.Catalogue;

/// <summary>A comparison once made (FR-301): what it compared and what it found.</summary>
public sealed record ComparisonOutcome(ComparisonBasis Basis, ComparisonFindings Findings)
{
    internal ComparisonState State() => Findings.State;

    internal ComparisonPrint Print() => Basis.Print;

    internal ComparedVersions Versions() => Basis.Versions;

    internal string ProposedDigest() => Basis.ProposedDigest();

    /// <summary>Its changes that break a consumer, operation by operation, in their order.</summary>
    internal IEnumerable<NamedChange> BreakingChanges() => Findings.Operations.SelectMany(operation => operation.BreakingChanges());

    /// <summary>Whether the shape in force it compared has this print.</summary>
    internal bool HasComparedInForce(OperationsPrint print) => Basis.HasCurrent(print);

    internal ComparisonOutcome MergedOn(DateTimeOffset mergedAt) => this with { Findings = Findings.MergedOn(mergedAt) };
}
