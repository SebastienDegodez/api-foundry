using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (A6.2): one row of
/// <c>personal_token_policy_decisions</c> per decision, holding the very JSON line the file mode appends (<see cref="FileTokenPolicyLines"/>).
/// One decision at a time for the instance: a transaction holds the journal, reads it, then appends to it.
/// </summary>
internal sealed class DatabaseTokenPolicyLines(IStateDatabase database) : ITokenPolicyLines
{
    private const string Insert = "INSERT INTO personal_token_policy_decisions (id, line) VALUES (@id, @line)";
    private const string Select = "SELECT line FROM personal_token_policy_decisions ORDER BY position";

    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.TokenPolicy, string.Empty, cancellationToken).ConfigureAwait(false);
        if (next(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false)) is not { } line)
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@id", id), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
