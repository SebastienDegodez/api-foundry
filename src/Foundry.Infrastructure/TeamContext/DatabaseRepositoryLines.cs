using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (A2.8): one row of
/// <c>team_repository_decisions</c> per decision, holding the very JSON line the file mode appends (<see cref="FileRepositoryLines"/>).
/// One decision at a time for the instance: a transaction holds the journal, reads it, then appends to it.
/// </summary>
internal sealed class DatabaseRepositoryLines(IStateDatabase database) : IRepositoryLines
{
    private const string Insert = "INSERT INTO team_repository_decisions (id, line) VALUES (@id, @line)";
    private const string Select = "SELECT line FROM team_repository_decisions ORDER BY position";

    public IAssignmentLines Assignments { get; } = new DatabaseAssignmentLines(database);

    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.TeamRepositories, string.Empty, cancellationToken).ConfigureAwait(false);
        if (next(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false)) is not { } line)
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@id", id), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
