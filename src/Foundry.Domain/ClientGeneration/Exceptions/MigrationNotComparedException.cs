namespace Foundry.Domain.ClientGeneration;

/// <summary>Refusal: the portal keeps no comparison of the version of the client with the one aimed at (FR-301, FR-505), so no change is classified between them.</summary>
public sealed class MigrationNotComparedException(ClientMigration migration) : Exception(Reason)
{
    /// <summary>The reason code of the refusal; the entry point picks the message.</summary>
    public const string Reason = "MigrationNotCompared";

    public ClientMigration Migration { get; } = migration;
}
