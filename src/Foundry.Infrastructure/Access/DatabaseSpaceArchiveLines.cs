using System.Data.Common;
using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (A2.2): one row of <c>space_archive_decisions</c> per
/// decision, holding the very JSON line the file mode appends (<see cref="FileSpaceArchiveLines"/>). One decision at a time for the instance: a
/// transaction holds the journal of the assignments, unless the decision needs none of it, then this one, reads them, then appends to it.
/// </summary>
internal sealed class DatabaseSpaceArchiveLines(IStateDatabase database) : ISpaceArchiveLines
{
    private const string Insert = "INSERT INTO space_archive_decisions (id, line) VALUES (@id, @line)";
    private const string Select = "SELECT line FROM space_archive_decisions ORDER BY position";

    public async Task<IReadOnlyList<string>> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAsync(string id, Func<KeptArchiveLines, string?> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.ApiAssignments, string.Empty, cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.SpaceArchives, string.Empty, cancellationToken).ConfigureAwait(false);
        var archives = await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false);
        await InsertAsync(transaction, id, next(new KeptArchiveLines(archives, await AssignmentsAsync(transaction, cancellationToken).ConfigureAwait(false))), cancellationToken).ConfigureAwait(false);
    }

    public async Task AppendAloneAsync(string id, Func<IReadOnlyList<string>, string?> next, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.SpaceArchives, string.Empty, cancellationToken).ConfigureAwait(false);
        await InsertAsync(transaction, id, next(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false)), cancellationToken).ConfigureAwait(false);
    }

    private static async Task<IReadOnlyList<string>> AssignmentsAsync(DbTransaction transaction, CancellationToken cancellationToken)
    {
        try
        {
            return await DatabaseAssignmentLines.LinesAsync(transaction.Connection!, transaction, cancellationToken).ConfigureAwait(false);
        }
        catch (DbException error)
        {
            throw new UnreadAssignmentsException(error);
        }
    }

    private static async Task InsertAsync(DbTransaction transaction, string id, string? line, CancellationToken cancellationToken)
    {
        if (line is null)
        {
            return;
        }

        await StateCommands.ExecuteAsync(transaction.Connection!, transaction, Insert, cancellationToken, ("@id", id), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
