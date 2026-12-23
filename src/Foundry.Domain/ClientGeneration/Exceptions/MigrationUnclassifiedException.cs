namespace Foundry.Domain.ClientGeneration;

/// <summary>Refusal: the portal could not classify the changes of the version aimed at (FR-301, FR-505), a contract it cannot read or too large.</summary>
public sealed class MigrationUnclassifiedException(ClientMigration migration) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MigrationUnclassified";

    public ClientMigration Migration { get; } = migration;
}
