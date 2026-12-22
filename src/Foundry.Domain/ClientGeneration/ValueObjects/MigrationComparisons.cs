namespace Foundry.Domain.ClientGeneration;

/// <summary>The comparisons of an API the portal keeps, first-class collection (FR-301, FR-505).</summary>
public sealed class MigrationComparisons(IEnumerable<MigrationComparison> comparisons)
{
    private readonly IReadOnlyList<MigrationComparison> comparisons = [.. comparisons];

    /// <summary>
    /// The changes of this very migration, as the portal classified them: Foundry never adds up two comparisons nor classifies
    /// anything itself. Without a comparison of the two versions, the target only proposed is told as such, any other pair is
    /// refused with <see cref="MigrationNotComparedException"/>.
    /// </summary>
    public ClassifiedChanges Of(ClientMigration migration)
    {
        ArgumentNullException.ThrowIfNull(migration);
        var compared = comparisons.Where(comparison => comparison.Compares(migration)).OrderByDescending(comparison => comparison.IsMerged()).FirstOrDefault()
            ?? comparisons.FirstOrDefault(comparison => comparison.OnlyProposes(migration));
        return compared?.Changes() ?? throw new MigrationNotComparedException(migration);
    }
}
