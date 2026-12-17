using System.Globalization;
using Dapper;
using Npgsql;

namespace Foundry.Infrastructure.Stores;

/// <summary>
/// The PostgreSQL database of the instance's state (<c>foundry.storage.mode</c> <c>postgresql</c>, PRD of the portal §12),
/// shared by every replica. Foundry never applies its schema: the chart's schema Job applies the declarative schema of the
/// chart's schema project with Atlas before the start. It is reached through the connection string of the file of
/// <c>foundry.storage.postgresql.connection-path</c>, the Secret the chart mounts read-only, never through a setting that
/// holds it (<see cref="PostgresConnectionUri"/>). Built at start, it reads the version of that schema (the default of
/// <c>foundry_schema.version</c>) and refuses, naming the version found and the one expected, a database at another version
/// or without a schema: it never creates nor changes a table, and no message of it names the connection string. Each
/// operation opens its own connection from the pool of one slim data source.
/// </summary>
internal sealed class PostgresStateDatabase : IStateDatabase, IDisposable, IAsyncDisposable
{
    /// <summary>The version of the schema this Foundry reads and writes: the default of <c>foundry_schema.version</c>.</summary>
    public const int SchemaVersion = 4;

    private const string VersionQuery =
        "SELECT column_default FROM information_schema.columns "
        + "WHERE table_schema = current_schema() AND table_name = 'foundry_schema' AND column_name = 'version'";

    private const string LockQuery = "SELECT pg_advisory_xact_lock(@kind, hashtext(@team))";

    private readonly NpgsqlDataSource dataSource;

    /// <param name="connectionPath">The file holding the connection URI, mounted from the connection Secret.</param>
    /// <exception cref="InvalidOperationException">The file holds no connection URI, or the database is at another version of the schema.</exception>
    public PostgresStateDatabase(string connectionPath)
    {
        dataSource = new NpgsqlSlimDataSourceBuilder(PostgresConnectionUri.Read(connectionPath)).Build();
        var found = VersionOf();
        if (found != SchemaVersion.ToString(CultureInfo.InvariantCulture))
        {
            dataSource.Dispose();
            // Stryker disable once String : exception message; the scenario reads the two versions it names (AC-06)
            throw new InvalidOperationException(
                $"The PostgreSQL database of {StateStorageModule.PostgresqlConnectionPath} has schema version {found}, Foundry expects version {SchemaVersion}: apply the schema of the chart (its schema Job, atlas schema apply --env postgresql) before starting Foundry");
        }
    }

    /// <summary>A connection open on the database, from the pool: the token stops the wait.</summary>
    internal async Task<NpgsqlConnection> OpenAsync(CancellationToken token) =>
        await dataSource.OpenConnectionAsync(token).ConfigureAwait(false);

    async Task<System.Data.Common.DbConnection> IStateDatabase.OpenConnectionAsync(CancellationToken token) => await OpenAsync(token).ConfigureAwait(false);

    Task IStateDatabase.HoldAsync(System.Data.Common.DbTransaction transaction, int lockKind, string teamSpace, CancellationToken token) =>
        LockAsync((NpgsqlTransaction)transaction, lockKind, teamSpace, token);

    string IStateDatabase.BytesOf(string column) => "octet_length(" + column + ")";

    /// <summary>
    /// Holds, until the transaction ends, the lock of the rows of that kind of that team space (design D4): a reading that
    /// decides a writing in the same transaction never sees a row another replica is changing meanwhile.
    /// </summary>
    internal static async Task LockAsync(NpgsqlTransaction transaction, int lockKind, string teamSpace, CancellationToken token) =>
        await ExecuteInTransactionAsync(transaction, LockQuery, token, ("@kind", lockKind), ("@team", teamSpace)).ConfigureAwait(false);

    /// <summary>
    /// Runs one statement of a transaction with its named parameters. Through Npgsql itself: Dapper.AOT does not intercept
    /// an <c>Execute</c> given a transaction, and Dapper's reflection would then reach Native AOT.
    /// </summary>
    internal static async Task ExecuteInTransactionAsync(NpgsqlTransaction transaction, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = Command(transaction.Connection!, transaction, sql, parameters);
        await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

    /// <summary>
    /// The rows of a query, each mapped as the reader reads it, in the order the query returns them: through ADO.NET, as
    /// Dapper.AOT refuses a <c>CommandDefinition</c>, the only way to give Dapper the token. Run in the transaction when one
    /// is given.
    /// </summary>
    internal static async Task<List<T>> RowsAsync<T>(
        NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql, Func<NpgsqlDataReader, T> row, CancellationToken token,
        params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, transaction, sql, parameters);
        await using var reader = await command.ExecuteReaderAsync(token).ConfigureAwait(false);
        var rows = new List<T>();
        while (await reader.ReadAsync(token).ConfigureAwait(false))
        {
            rows.Add(row(reader));
        }

        return rows;
    }

    /// <summary>A statement run outside a transaction: the rows it changed.</summary>
    internal static async Task<int> ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, null, sql, parameters);
        return await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

    public void Dispose() => dataSource.Dispose();

    public ValueTask DisposeAsync() => dataSource.DisposeAsync();

    private static NpgsqlCommand Command(NpgsqlConnection connection, NpgsqlTransaction? transaction, string sql, (string Name, object Value)[] parameters)
    {
        var command = new NpgsqlCommand(sql, connection, transaction);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }

    /// <summary>The version the schema of the database carries; <c>none</c> without one.</summary>
    private string VersionOf()
    {
        using var connection = dataSource.OpenConnection();
        return connection.QuerySingleOrDefault<string>(VersionQuery) ?? "none";
    }
}
