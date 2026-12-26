using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of a journal in the database of the instance's state, SQLite or PostgreSQL: one row per decision, holding the very JSON line the file mode
/// appends (<see cref="FileJournalLines"/>). One decision at a time for the instance: a transaction holds the journal, reads it, then appends to it.
/// </summary>
internal abstract class DatabaseJournalLines(IStateDatabase database, JournalTable table) : IJournalLines
{
    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, table.Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(string id, Func<IReadOnlyList<string>, string> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, table.Lock, string.Empty, cancellationToken).ConfigureAwait(false);
        var kept = await StateCommands.TextsAsync(connection, transaction, table.Select, cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, transaction, table.Insert, cancellationToken, ("@id", id), ("@line", next(kept))).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
