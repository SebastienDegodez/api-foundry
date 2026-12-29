using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (A6.5): one row of
/// <c>agent_steps</c> per step, holding the very JSON line the file mode appends (<see cref="FileAgentLines"/>).
/// One step at a time for the instance: a transaction holds the journal, reads it, then appends to it.
/// </summary>
internal sealed class DatabaseAgentLines(IStateDatabase database) : IAgentLines
{
    private const string Insert = "INSERT INTO agent_steps (line) VALUES (@line)";
    private const string Select = "SELECT line FROM agent_steps ORDER BY position";

    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.Agents, string.Empty, cancellationToken).ConfigureAwait(false);
        if (next(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false)) is not { } line)
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
