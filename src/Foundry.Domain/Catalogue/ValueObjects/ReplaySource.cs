namespace Foundry.Domain.Catalogue;

/// <summary>
/// What a replay writes from (FR-302): the comparison of the version proposed, and the entry of the version in force whose
/// verified examples it writes again.
/// </summary>
public sealed record ReplaySource(VersionComparison Comparison, CatalogueEntry InForce)
{
    /// <summary>The verified examples of the version in force, those of an operation the new version removes left out (Q1).</summary>
    public ReplaySelection Selection() => ReplaySelection.Of(InForce.Examples, Comparison.RemovedOperations());
}
