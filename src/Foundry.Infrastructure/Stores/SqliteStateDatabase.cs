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
internal sealed class SqliteStateDatabase : IStateDatabase
{
    /// <summary>The version of the schema this Foundry reads and writes: the default of <c>foundry_schema.version</c>.</summary>
    public const int SchemaVersion = 17;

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

    async Task<System.Data.Common.DbConnection> IStateDatabase.OpenConnectionAsync(CancellationToken token) => await OpenAsync(token).ConfigureAwait(false);

    System.Data.Common.DbConnection IStateDatabase.OpenConnection() => Open();

    /// <summary>Nothing to hold: one replica writes, and the transaction holds the write lock of the database once it writes.</summary>
    Task IStateDatabase.HoldAsync(System.Data.Common.DbTransaction transaction, int lockKind, string teamSpace, CancellationToken token) => Task.CompletedTask;

    string IStateDatabase.BytesOf(string column) => "length(CAST(" + column + " AS BLOB))";

    /// <summary>
    /// The asynchronous form of <see cref="Open"/>: the connection opens without blocking the thread, and the token stops
    /// the wait for another writer.
    /// </summary>
    internal async Task<SqliteConnection> OpenAsync(CancellationToken token)
    {
        var connection = new SqliteConnection(connectionString);
        try
        {
            await connection.OpenAsync(token).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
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

    /// <summary>
    /// The asynchronous form of <see cref="Write"/>: the same command through <c>ExecuteNonQueryAsync</c>, the token last
    /// among the arguments that precede the named parameters.
    /// </summary>
    internal static async Task WriteAsync(SqliteTransaction transaction, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

    /// <summary>
    /// The rows of a query, each mapped as the reader reads it, in the order the query returns them: through ADO.NET, as
    /// Dapper.AOT refuses a <c>CommandDefinition</c>. Run in the transaction when one is given.
    /// </summary>
    internal static async Task<List<T>> RowsAsync<T>(
        SqliteConnection connection, SqliteTransaction? transaction, string sql, Func<SqliteDataReader, T> row, CancellationToken token,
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

    /// <summary>The asynchronous form of a statement run outside a transaction, through <c>ExecuteNonQueryAsync</c>: the rows it changed.</summary>
    internal static async Task<int> ExecuteAsync(SqliteConnection connection, string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var command = Command(connection, null, sql, parameters);
        return await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

    private static SqliteCommand Command(SqliteConnection connection, SqliteTransaction? transaction, string sql, (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }

    /// <summary>The version the schema of the database carries; <c>none</c> without one.</summary>
    private string VersionOf()
    {
        using var connection = Open();
        return connection.QuerySingleOrDefault<string>(VersionQuery) ?? "none";
    }

    /// <summary>
    /// The asynchronous form of the version read at start: the value of the default of <c>foundry_schema.version</c>
    /// through <c>ExecuteScalarAsync</c>, <c>none</c> without one.
    /// </summary>
    internal async Task<string> VersionAsync(CancellationToken token)
    {
        await using var connection = await OpenAsync(token).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = VersionQuery;
        var value = await command.ExecuteScalarAsync(token).ConfigureAwait(false);
        return value as string ?? "none";
    }

    /// <summary>Whether the database file opens and answers (design D6 of #618): a state, never an error.</summary>
    internal async Task<bool> AnswersAsync(CancellationToken token)
    {
        try
        {
            return await VersionAsync(token).ConfigureAwait(false) != "none";
        }
        catch (SqliteException)
        {
            return false;
        }
    }
}
