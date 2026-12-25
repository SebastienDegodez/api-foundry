using System.Data.Common;
using Foundry.Domain.Access;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the requests in the database of the instance's state, SQLite or PostgreSQL (A2.10): one row of <c>space_join_requests</c> each,
/// the very JSON line the file mode appends (<see cref="FileJoinRequestLines"/>). One decision on a request at a time for the instance: a
/// transaction holds them, reads them with the roles, then appends to either.
/// </summary>
internal sealed class DatabaseJoinRequestLines(IStateDatabase database) : IJoinRequestLines
{
    private const string Insert = "INSERT INTO space_join_requests (line) VALUES (@line)";
    private const string Select = "SELECT line FROM space_join_requests ORDER BY position";

    public async Task<KeptJoinLines> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await LinesAsync(connection, null, cancellationToken).ConfigureAwait(false);
    }

    public Task AppendAsync(Func<KeptJoinLines, string> next, CancellationToken cancellationToken) => HoldingAsync((transaction, kept) =>
        StateCommands.ExecuteAsync(transaction.Connection!, transaction, Insert, cancellationToken, ("@line", next(kept))), cancellationToken);

    public Task GiveAsync(RoleDecisionId id, Func<KeptJoinLines, JoinAcceptance> next, CancellationToken cancellationToken) => HoldingAsync((transaction, kept) =>
    {
        var (space, decision) = next(kept);
        return DatabaseRoleJournal.AppendAsync(transaction.Connection!, transaction, id, space, decision, cancellationToken);
    }, cancellationToken);

    private async Task HoldingAsync(Func<DbTransaction, KeptJoinLines, Task> write, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.JoinRequests, string.Empty, cancellationToken).ConfigureAwait(false);
        await write(transaction, await LinesAsync(connection, transaction, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<KeptJoinLines> LinesAsync(DbConnection connection, DbTransaction? transaction, CancellationToken cancellationToken) =>
        new(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false),
            await DatabaseRoleJournal.LinesAsync(connection, transaction, cancellationToken).ConfigureAwait(false));
}
