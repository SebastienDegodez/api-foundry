using System.Globalization;
using Dapper;
using Microsoft.Data.Sqlite;

[module: DapperAot]

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The SQLite database of the instance's state (<c>foundry.storage.mode</c> <c>sqlite</c>, PRD of the portal §12): one file
/// on a volume of its own, written by one replica. Foundry never applies its schema: the chart's schema Job applies the
/// declarative schema of the chart's schema project with Atlas before the start. Built at start, it reads the version of
/// that schema (the default of <c>foundry_schema.version</c>) and refuses, naming the version found and the one expected,
/// a database at another version, without a schema, or missing: it never creates the file nor changes a table. Then it
/// turns on write-ahead logging, so that a reading never waits for a writing. Each operation opens its own connection
/// (pooled) and waits up to 30 seconds for another writer.
/// </summary>
public sealed class SqliteStateDatabase
{
    /// <summary>The version of the schema this Foundry reads and writes: the default of <c>foundry_schema.version</c>.</summary>
    public const int SchemaVersion = 1;

    private const string VersionQuery = "SELECT dflt_value FROM pragma_table_info('foundry_schema') WHERE name = 'version'";

    private readonly string connectionString;

    /// <param name="path">The database file, whose schema the chart's schema Job applied.</param>
    /// <exception cref="InvalidOperationException">The database is missing, or at another version of the schema.</exception>
    public SqliteStateDatabase(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var file = Path.GetFullPath(path);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = file,
            Mode = SqliteOpenMode.ReadWrite,
            DefaultTimeout = 30,
        }.ToString();
        var found = File.Exists(file) ? VersionOf() : "none";
        if (found != SchemaVersion.ToString(CultureInfo.InvariantCulture))
        {
            // Stryker disable once String : exception message; the scenario reads the two versions it names (AC-09)
            throw new InvalidOperationException(
                $"The SQLite database {file} has schema version {found}, Foundry expects version {SchemaVersion}: apply the schema of the chart (its schema Job, atlas schema apply) before starting Foundry");
        }

        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode = WAL";
        command.ExecuteNonQuery();
    }

    /// <summary>A connection open on the database.</summary>
    internal SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>
    /// Runs one write of a transaction with its named parameters. Through Microsoft.Data.Sqlite itself: Dapper.AOT does
    /// not intercept an <c>Execute</c> given a transaction, and Dapper's reflection would then reach Native AOT.
    /// </summary>
    internal static void Write(SqliteTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        using var command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        command.ExecuteNonQuery();
    }

    /// <summary>The version the schema of the database carries; <c>none</c> without one.</summary>
    private string VersionOf()
    {
        using var connection = Open();
        return connection.QuerySingleOrDefault<string>(VersionQuery) ?? "none";
    }
}
