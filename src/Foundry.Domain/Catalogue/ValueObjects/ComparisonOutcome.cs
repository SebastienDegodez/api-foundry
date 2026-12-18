namespace Foundry.Domain.Catalogue;

/// <summary>A comparison once made (FR-301): what it compared and what it found.</summary>
public sealed record ComparisonOutcome(ComparisonBasis Basis, ComparisonFindings Findings)
{
    internal ComparisonState State() => Findings.State;

    internal ComparisonPrint Print() => Basis.Print;

    /// <summary>The version in force and the version proposed it compared.</summary>
    internal ComparedVersions Versions() => Basis.Versions;

    internal string ProposedDigest() => Basis.ProposedDigest();

    /// <summary>The operations of which a change breaks a consumer (Q2 of FR-303).</summary>
    internal IEnumerable<ChangedOperation> BreakingOperations() => Findings.BreakingOperations();

    /// <summary>Its changes that break a consumer, operation by operation, in their order.</summary>
    internal IEnumerable<NamedChange> BreakingChanges() => Findings.Operations.SelectMany(operation => operation.BreakingChanges());

    /// <summary>Whether the shape in force it compared has this print.</summary>
    internal bool HasComparedInForce(OperationsPrint print) => Basis.HasCurrent(print);

    internal ComparisonOutcome MergedOn(DateTimeOffset mergedAt) => this with { Findings = Findings.MergedOn(mergedAt) };
}
