namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The PostgreSQL database of the instance's state (<c>foundry.storage.mode</c> <c>postgresql</c>, PRD of the portal §12),
/// shared by every replica. Foundry never applies its schema: the chart's schema Job applies the declarative schema of the
/// chart's schema project with Atlas before the start. It is reached through the connection string of the file of
/// <c>foundry.storage.postgresql.connection-path</c>, the Secret the chart mounts read-only, never through a setting that
/// holds it.
/// </summary>
internal sealed class PostgresStateDatabase
{
    /// <summary>The version of the schema this Foundry reads and writes: the default of <c>foundry_schema.version</c>.</summary>
    public const int SchemaVersion = 1;

    /// <param name="connectionPath">The file holding the connection string, mounted from the connection Secret.</param>
    public PostgresStateDatabase(string connectionPath)
    {
        ConnectionPath = connectionPath;
    }

    /// <summary>The file holding the connection string.</summary>
    internal string ConnectionPath { get; }
}
