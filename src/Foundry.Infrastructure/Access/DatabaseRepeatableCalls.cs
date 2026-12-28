using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The calls asked with an idempotency key in the database of the instance's state, SQLite or PostgreSQL: one row of
/// <c>repeatable_calls</c> per key. The primary key lets one call alone take it, whatever the replica; a start deletes the rows past
/// their time.
/// </summary>
internal sealed class DatabaseRepeatableCalls(IStateDatabase database, TimeProvider clock) : IRepeatableCallRepository
{
    private const string Select = "SELECT document FROM repeatable_calls WHERE id = @id AND expires_at > @now";
    private const string Insert = "INSERT INTO repeatable_calls (id, document, expires_at) VALUES (@id, @document, @end) ON CONFLICT (id) DO ";
    private const string ForgetEnded = "DELETE FROM repeatable_calls WHERE expires_at <= @now";
    private const string Delete = "DELETE FROM repeatable_calls WHERE id = @id";

    public async Task<RepeatableCall?> FindAsync(RepeatableCallId id, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        var rows = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@id", id.Value), ("@now", Now()));
        return rows is [var document] ? RepeatableCallDocument.Read(id, document) : null;
    }

    public async Task AddAsync(RepeatableCall repeatable, DateTimeOffset until, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await StateCommands.ExecuteAsync(connection, null, ForgetEnded, cancellationToken, ("@now", Now()));
        if (await StateCommands.ExecuteAsync(connection, null, Insert + "NOTHING", cancellationToken, RowOf(repeatable, until)) == 0)
        {
            throw new FirstCallRunningException();
        }
    }

    public async Task SaveAsync(RepeatableCall repeatable, DateTimeOffset until, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await StateCommands.ExecuteAsync(
            connection, null, Insert + "UPDATE SET document = excluded.document, expires_at = excluded.expires_at", cancellationToken, RowOf(repeatable, until));
    }

    public async Task RemoveAsync(RepeatableCallId id, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await StateCommands.ExecuteAsync(connection, null, Delete, cancellationToken, ("@id", id.Value));
    }

    private static (string Name, object Value)[] RowOf(RepeatableCall call, DateTimeOffset until) =>
        [("@id", call.Id.Value), ("@document", RepeatableCallDocument.TextOf(call)), ("@end", until.ToUnixTimeMilliseconds())];

    private long Now() => clock.GetUtcNow().ToUnixTimeMilliseconds();
}
