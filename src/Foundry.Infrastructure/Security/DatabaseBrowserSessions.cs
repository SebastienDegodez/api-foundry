using System.Data.Common;
using Foundry.Infrastructure.Stores;
using Microsoft.Extensions.Caching.Distributed;

namespace Foundry.Infrastructure.Security;

/// <summary>
/// The sessions of the browser in the database of the instance's state, SQLite or PostgreSQL (PRD of the portal §12): one
/// row of <c>browser_sessions</c> per session, its ticket and its end (milliseconds since 1970). An ended session reads as
/// none; keeping a session replaces the former and deletes the rows of the sessions that ended. Synchronous and asynchronous:
/// the cookie handler calls the asynchronous forms.
/// </summary>
internal sealed class DatabaseBrowserSessions(IStateDatabase database, TimeProvider clock) : IDistributedCache
{
    private const string Select = "SELECT ticket FROM browser_sessions WHERE id = @id AND expires_at > @now";
    private const string Upsert = "INSERT INTO browser_sessions (id, ticket, expires_at) VALUES (@id, @ticket, @end) "
        + "ON CONFLICT (id) DO UPDATE SET ticket = excluded.ticket, expires_at = excluded.expires_at";
    private const string ForgetEnded = "DELETE FROM browser_sessions WHERE expires_at <= @now";
    private const string Delete = "DELETE FROM browser_sessions WHERE id = @id";

    public byte[]? Get(string key)
    {
        using var connection = database.OpenConnection();
        using var command = Command(connection, Select, ("@id", key), ("@now", Now()));
        return command.ExecuteScalar() as byte[];
    }

    public async Task<byte[]?> GetAsync(string key, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token).ConfigureAwait(false);
        await using var command = Command(connection, Select, ("@id", key), ("@now", Now()));
        return await command.ExecuteScalarAsync(token).ConfigureAwait(false) as byte[];
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        var end = BrowserSessionEnd.Of(options, clock).ToUnixTimeMilliseconds();
        using var connection = database.OpenConnection();
        using (var forget = Command(connection, ForgetEnded, ("@now", Now())))
        {
            forget.ExecuteNonQuery();
        }

        using var upsert = Command(connection, Upsert, ("@id", key), ("@ticket", value), ("@end", end));
        upsert.ExecuteNonQuery();
    }

    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token)
    {
        var end = BrowserSessionEnd.Of(options, clock).ToUnixTimeMilliseconds();
        await using var connection = await database.OpenConnectionAsync(token).ConfigureAwait(false);
        await using (var forget = Command(connection, ForgetEnded, ("@now", Now())))
        {
            await forget.ExecuteNonQueryAsync(token).ConfigureAwait(false);
        }

        await using var upsert = Command(connection, Upsert, ("@id", key), ("@ticket", value), ("@end", end));
        await upsert.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

    /// <summary>Nothing to do: the cookie handler keeps the session again, with its new end, at each renewal.</summary>
    public void Refresh(string key)
    {
    }

    public Task RefreshAsync(string key, CancellationToken token) => Task.CompletedTask;

    public void Remove(string key)
    {
        using var connection = database.OpenConnection();
        using var command = Command(connection, Delete, ("@id", key));
        command.ExecuteNonQuery();
    }

    public async Task RemoveAsync(string key, CancellationToken token)
    {
        await using var connection = await database.OpenConnectionAsync(token).ConfigureAwait(false);
        await using var command = Command(connection, Delete, ("@id", key));
        await command.ExecuteNonQueryAsync(token).ConfigureAwait(false);
    }

    private long Now() => clock.GetUtcNow().ToUnixTimeMilliseconds();

    private static DbCommand Command(DbConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        return command;
    }
}
