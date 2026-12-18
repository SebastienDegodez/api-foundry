namespace Foundry.Domain.Catalogue;

/// <summary>
/// A version proposed whose replay is to open (FR-302): its comparison, the entry of the version in force, and the verified
/// examples the replay writes again.
/// </summary>
public sealed record ReplayToOpen(VersionComparison Comparison, CatalogueEntry InForce)
{
    /// <summary>The verified examples of the version in force, those of an operation the new version removes left out (Q1).</summary>
    public ReplaySelection Selection() => ReplaySelection.Of(InForce.Examples, Comparison.RemovedOperations());
}
