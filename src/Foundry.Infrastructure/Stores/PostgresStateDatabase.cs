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
    public const int SchemaVersion = 17;

    private const string VersionQuery =
        "SELECT column_default FROM information_schema.columns "
        + "WHERE table_schema = current_schema() AND table_name = 'foundry_schema' AND column_name = 'version'";

    private const string LockQuery = "SELECT pg_advisory_xact_lock(@kind, hashtext(@team))";

    /// <summary>How long the question « does the database answer? » of the Settings screen waits (#618 AC-04).</summary>
    private static readonly TimeSpan AnswerWait = TimeSpan.FromSeconds(2);

    private readonly NpgsqlDataSource dataSource;

    /// <summary>Whether the version of the schema was read and is the one expected: read at start, or at the first connection that succeeds.</summary>
    private volatile bool verified;

    /// <param name="connectionPath">The file holding the connection URI, mounted from the connection Secret.</param>
    /// <exception cref="InvalidOperationException">The file holds no connection URI, or the database is at another version of the schema.</exception>
    public PostgresStateDatabase(string connectionPath)
    {
        dataSource = new NpgsqlSlimDataSourceBuilder(PostgresConnectionUri.Read(connectionPath)).Build();
        try
        {
            using var connection = dataSource.OpenConnection();
            // Through Npgsql itself: Dapper.AOT left this call to Dapper's reflection, which Native AOT refuses.
            using var version = new NpgsqlCommand(VersionQuery, connection);
            Accept(version.ExecuteScalar() as string);
        }
        catch (InvalidOperationException)
        {
            dataSource.Dispose();
            throw;
        }
        catch (Exception unanswered) when (IsUnanswered(unanswered))
        {
            // A database that does not answer never stops the start (#618 AC-04): its version is read at the first
            // connection that succeeds. The message never names the connection string, which may hold a password.
            // Stryker disable once String : log text; the start that goes on is the tested contract (AC-04)
            StoreFiles.Warn("The PostgreSQL database of " + StateStorageModule.PostgresqlConnectionPath
                + " does not answer at start (" + unanswered.GetType().Name + "): Foundry starts and reads its schema version at the first connection");
        }
    }

    /// <summary>
    /// A connection open on the database, from the pool: the token stops the wait. The first one that succeeds after a start
    /// without database reads the version of the schema, and refuses another one as the start would.
    /// </summary>
    /// <exception cref="InvalidOperationException">The database is at another version of the schema.</exception>
    internal async Task<NpgsqlConnection> OpenAsync(CancellationToken token)
    {
        var connection = await dataSource.OpenConnectionAsync(token).ConfigureAwait(false);
        if (!verified)
        {
            try
            {
                var versions = await RowsAsync(connection, null, VersionQuery, reader => reader.IsDBNull(0) ? null : reader.GetString(0), token).ConfigureAwait(false);
                Accept(versions.SingleOrDefault());
            }
            catch
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }
        }

        return connection;
    }

    /// <summary>Whether the database answers within two seconds (the Settings screen, #618 AC-04): a state, never an error.</summary>
    internal async Task<bool> AnswersAsync(CancellationToken token)
    {
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(token);
        bounded.CancelAfter(AnswerWait);
        try
        {
            await using var connection = await dataSource.OpenConnectionAsync(bounded.Token).ConfigureAwait(false);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(bounded.Token).ConfigureAwait(false);
            return true;
        }
        catch (Exception unanswered) when (IsUnanswered(unanswered) || (unanswered is OperationCanceledException && !token.IsCancellationRequested))
        {
            return false;
        }
    }

    async Task<System.Data.Common.DbConnection> IStateDatabase.OpenConnectionAsync(CancellationToken token) => await OpenAsync(token).ConfigureAwait(false);

    System.Data.Common.DbConnection IStateDatabase.OpenConnection() => dataSource.OpenConnection();

    Task IStateDatabase.HoldAsync(System.Data.Common.DbTransaction transaction, int lockKind, string teamSpace, CancellationToken token) =>
        LockAsync((NpgsqlTransaction)transaction, lockKind, teamSpace, token);

    string IStateDatabase.BytesOf(string column) => "octet_length(" + column + ")";

    /// <summary>
    /// Holds, until the transaction ends, the lock of the rows of that kind of that team space (design D4): a reading that
    /// decides a writing in the same transaction never sees a row another replica is changing meanwhile. It waits for
    /// the timeout of a command, or for the patience given.
    /// </summary>
    internal static async Task LockAsync(NpgsqlTransaction transaction, int lockKind, string teamSpace, CancellationToken token, TimeSpan? patience = null)
    {
        await using var command = Command(transaction.Connection!, transaction, LockQuery, [("@kind", lockKind), ("@team", teamSpace)]);
        if (patience is { } longer)
        {
            command.CommandTimeout = (int)longer.TotalSeconds;
        }

        await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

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

    /// <summary>A failure to reach or to use the database (down, unknown, slow, starting or refusing the role): never Foundry's own refusal of a version.</summary>
    private static bool IsUnanswered(Exception failure) => failure is NpgsqlException or TimeoutException;

    /// <summary>Reads the version the schema of the database carries, and refuses another one than <see cref="SchemaVersion"/>.</summary>
    /// <exception cref="InvalidOperationException">The database is at another version of the schema, or has none.</exception>
    private void Accept(string? version)
    {
        var found = version ?? "none";
        if (found != SchemaVersion.ToString(CultureInfo.InvariantCulture))
        {
            // Stryker disable once String : exception message; the scenario reads the two versions it names (AC-06)
            throw new InvalidOperationException(
                $"The PostgreSQL database of {StateStorageModule.PostgresqlConnectionPath} has schema version {found}, Foundry expects version {SchemaVersion}: apply the schema of the chart (its schema Job, atlas schema apply --env postgresql) before starting Foundry");
        }

        verified = true;
    }
}
