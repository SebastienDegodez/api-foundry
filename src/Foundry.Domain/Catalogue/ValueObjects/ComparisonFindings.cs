namespace Foundry.Domain.Catalogue;

/// <summary>What a comparison found (FR-301, NFR-03): when it was made and what became of its pull request, and the changes.</summary>
public sealed record ComparisonFindings(ComparisonState State, ChangedOperations Operations)
{
    /// <summary>The operations of which a change breaks a consumer (Q2 of FR-303).</summary>
    internal IEnumerable<ChangedOperation> BreakingOperations() => Operations.ThatBreak();

    internal ComparisonFindings MergedOn(DateTimeOffset mergedAt) => this with { State = State.MergedOn(mergedAt) };
}
