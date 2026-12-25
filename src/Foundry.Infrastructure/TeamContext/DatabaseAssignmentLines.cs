using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (A4.1): one row of
/// <c>api_assignment_decisions</c> per decision, holding the very JSON line the file mode appends (<see cref="FileAssignmentLines"/>).
/// One decision at a time for the instance: a transaction holds the journal, reads it, then appends to it.
/// </summary>
internal sealed class DatabaseAssignmentLines(IStateDatabase database) : IAssignmentLines
{
    private const string Insert = "INSERT INTO api_assignment_decisions (id, line) VALUES (@id, @line)";
    private const string Select = "SELECT line FROM api_assignment_decisions ORDER BY position";

    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(string id, Func<IReadOnlyList<string>, CancellationToken, Task<string?>> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.ApiAssignments, string.Empty, cancellationToken).ConfigureAwait(false);
        var kept = await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false);
        if (await next(kept, cancellationToken).ConfigureAwait(false) is not { } line)
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@id", id), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
