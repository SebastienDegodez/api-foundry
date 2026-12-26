using System.Data.Common;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The lines of the claims in the database of the instance's state, SQLite or PostgreSQL (A4.4): one row of <c>api_claims</c> each, the very
/// JSON line the file mode appends (<see cref="FileApiClaimLines"/>). One decision on a claim at a time for the instance: a transaction holds
/// them, reads them with the assignments, then appends to either; to assign an API, it holds the assignments too, always second.
/// </summary>
internal sealed class DatabaseApiClaimLines(IStateDatabase database) : IApiClaimLines
{
    private const string Insert = "INSERT INTO api_claims (line) VALUES (@line)";
    private const string Select = "SELECT line FROM api_claims ORDER BY position";

    public async Task<KeptClaimLines> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await LinesAsync(connection, null, cancellationToken).ConfigureAwait(false);
    }

    public Task AppendAsync(Func<KeptClaimLines, CancellationToken, Task<string>> next, CancellationToken cancellationToken) =>
        HoldingAsync([PostgresLockKinds.ApiClaims], async (transaction, kept) => await StateCommands.ExecuteAsync(
            transaction.Connection!, transaction, Insert, cancellationToken, ("@line", await next(kept, cancellationToken).ConfigureAwait(false))).ConfigureAwait(false), cancellationToken);

    public Task AssignAsync(string id, Func<KeptClaimLines, CancellationToken, Task<string>> next, CancellationToken cancellationToken) =>
        HoldingAsync([PostgresLockKinds.ApiClaims, PostgresLockKinds.ApiAssignments], async (transaction, kept) => await DatabaseAssignmentLines.InsertAsync(
            transaction, id, await next(kept, cancellationToken).ConfigureAwait(false), cancellationToken).ConfigureAwait(false), cancellationToken);

    private async Task HoldingAsync(IReadOnlyList<int> held, Func<DbTransaction, KeptClaimLines, Task> write, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        foreach (var kind in held)
        {
            await database.HoldAsync(transaction, kind, string.Empty, cancellationToken).ConfigureAwait(false);
        }

        await write(transaction, await LinesAsync(connection, transaction, cancellationToken).ConfigureAwait(false)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    private static async Task<KeptClaimLines> LinesAsync(DbConnection connection, DbTransaction? transaction, CancellationToken cancellationToken) =>
        new(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false),
            await DatabaseAssignmentLines.LinesAsync(connection, transaction, cancellationToken).ConfigureAwait(false));
}
