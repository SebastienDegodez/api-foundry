namespace Foundry.Domain.Catalogue;

/// <summary>What a comparison found (FR-301, NFR-03): when it was made and what became of its pull request, and the changes.</summary>
public sealed record ComparisonFindings(ComparisonState State, ChangedOperations Operations)
{
    internal ComparisonFindings MergedOn(DateTimeOffset mergedAt) => this with { State = State.MergedOn(mergedAt) };
}
