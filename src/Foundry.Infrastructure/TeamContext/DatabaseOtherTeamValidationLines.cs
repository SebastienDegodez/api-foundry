using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (A4.7): one row of
/// <c>other_team_validation_decisions</c> per decision, holding the very JSON line the file mode appends (<see cref="FileOtherTeamValidationLines"/>).
/// It is appended by a transaction that holds the claims (<see cref="PostgresLockKinds.ApiClaims"/>), as every answer to one does: of a
/// decision and a validation at once, one comes after the other. No lock of its own, then.
/// </summary>
internal sealed class DatabaseOtherTeamValidationLines(IStateDatabase database) : IOtherTeamValidationLines
{
    private const string Insert = "INSERT INTO other_team_validation_decisions (id, line) VALUES (@id, @line)";
    private const string Select = "SELECT line FROM other_team_validation_decisions ORDER BY position";

    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.ApiClaims, string.Empty, cancellationToken).ConfigureAwait(false);
        if (next(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false)) is not { } line)
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@id", id), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
