using Foundry.Infrastructure.Stores;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Infrastructure.Access;

/// <summary>
/// The lines of the journal in the database of the instance's state, SQLite or PostgreSQL (A2.2): one row of <c>space_archive_decisions</c> per
/// decision, holding the very JSON line the file mode appends (<see cref="FileSpaceArchiveLines"/>). One decision at a time for the instance: a
/// transaction holds the journal of the assignments, then this one, reads both, then appends to it.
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
        var kept = new KeptArchiveLines(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false),
            await DatabaseAssignmentLines.LinesAsync(connection, transaction, cancellationToken).ConfigureAwait(false));
        if (next(kept) is not { } line)
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@id", id), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
