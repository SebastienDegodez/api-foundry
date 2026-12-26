using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (EP-007): one row of <c>trusted_forge_decisions</c>
/// per decision, holding the very JSON line the file mode appends (<see cref="FileForgeTrustLines"/>). One decision at a time for the
/// instance: a transaction holds the journal, reads it, then appends to it.
/// </summary>
internal sealed class DatabaseForgeTrustLines(IStateDatabase database) : IForgeTrustLines
{
    private const string Insert = "INSERT INTO trusted_forge_decisions (id, line) VALUES (@id, @line)";
    private const string Select = "SELECT line FROM trusted_forge_decisions ORDER BY position";

    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(string id, Func<IReadOnlyList<string>, string> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.TrustedForges, string.Empty, cancellationToken).ConfigureAwait(false);
        var kept = await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@id", id), ("@line", next(kept))).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
