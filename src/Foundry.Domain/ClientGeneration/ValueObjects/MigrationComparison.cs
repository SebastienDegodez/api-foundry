namespace Foundry.Domain.ClientGeneration;

/// <summary>A comparison of two versions of an API the portal keeps (FR-301, FR-505).</summary>
public sealed record MigrationComparison(ClientMigration Migration, ComparisonReading Reading)
{
    /// <summary>
    /// The changes a client can migrate with. The one place that decides which version is a target: a version merged in the
    /// portal. One only proposed is refused (<see cref="MigrationOnlyProposedException"/>), as is one whose changes the portal
    /// could not classify (<see cref="MigrationUnclassifiedException"/>).
    /// </summary>
    public ClassifiedChanges Changes() => Reading.Standing switch
    {
        ComparisonStanding.Merged => Reading.Changes,
        ComparisonStanding.Proposed => throw new MigrationOnlyProposedException(Migration.Target),
        _ => throw new MigrationUnclassifiedException(Migration),
    };

    internal bool Compares(ClientMigration migration) => Migration == migration;

    internal bool OnlyProposes(ClientMigration migration) => Reading.Standing == ComparisonStanding.Proposed && Migration.Target == migration.Target;

    internal bool IsMerged() => Reading.Standing != ComparisonStanding.Proposed;
}
