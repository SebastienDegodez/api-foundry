using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;
using Npgsql;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The memory journal of every team space in the PostgreSQL database every replica shares (E4.2, PRD H1, PRD of the portal
/// §12, #618): one row of <c>team_memory</c> per confirmation or discard for good, holding the very JSON line the file mode
/// appends (<see cref="FileMemoryJournal"/>), in position order, never rewritten, with the same bounds as the file and SQLite
/// modes: only the confirmations of the last <see cref="FileMemoryJournal.Tail"/> bytes are read; the discards hold at most
/// <see cref="FileMemoryJournal.MostDiscards"/> bytes, a discard beyond them refused (<see cref="TeamMemoryFullException"/>).
/// Its room is measured and the row added in one transaction under the advisory lock of the memory of its team space
/// (design D4): two replicas discarding at once never pass the bound together. A row it cannot read is skipped and
/// reported to <c>skipped</c>. A team space reads only its own rows (§11 Isolation).
/// </summary>
internal sealed class PostgresMemoryJournal : IMemoryJournalGateway
{
    private const string Insert = "INSERT INTO team_memory (team_space, discarded, line) VALUES (@team, @discarded, @line)";

    /// <summary>The discards of a team space whose lines, counted from the first, fit in the bound.</summary>
    private const string FirstDiscards =
        "SELECT line FROM (SELECT position, line, SUM(octet_length(line) + 1) OVER (ORDER BY position) AS size FROM team_memory "
        + "WHERE team_space = @team AND discarded) AS kept WHERE size <= @most ORDER BY position";

    /// <summary>The bytes the discards of a team space hold, each line counted with its end of line.</summary>
    private const string HeldDiscards =
        "SELECT COALESCE(SUM(octet_length(line) + 1), 0)::bigint FROM team_memory WHERE team_space = @team AND discarded";

    /// <summary>The confirmations of a team space whose lines, counted from the last, fit in the bound.</summary>
    private const string LastConfirmations =
        "SELECT line FROM (SELECT position, line, SUM(octet_length(line) + 1) OVER (ORDER BY position DESC) AS size FROM team_memory "
        + "WHERE team_space = @team AND NOT discarded) AS kept WHERE size <= @most ORDER BY position";

    private readonly PostgresStateDatabase database;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock each entry is stamped with.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public PostgresMemoryJournal(PostgresStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(entry);
        var line = StoredMemoryLines.LineOf(entry, author, time.GetUtcNow());
        var discarded = entry.Verdict == MemoryVerdict.Discarded;
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        if (discarded)
        {
            await PostgresStateDatabase.LockAsync(transaction, PostgresLockKinds.TeamMemory, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
            var held = await PostgresStateDatabase.RowsAsync(connection, transaction, HeldDiscards, row => row.GetInt64(0), cancellationToken,
                ("@team", teamSpaceId.Value)).ConfigureAwait(false);
            StoredMemoryLines.RefuseBeyondTheRoom(teamSpaceId, held[0], line);
        }

        await PostgresStateDatabase.ExecuteInTransactionAsync(transaction, Insert, cancellationToken,
            ("@team", teamSpaceId.Value), ("@discarded", discarded), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The discards that fit in their room, then the confirmations of the tail.</summary>
    public async ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var discarded = await LinesAsync(connection, FirstDiscards, teamSpaceId, FileMemoryJournal.MostDiscards, cancellationToken).ConfigureAwait(false);
        var confirmed = await LinesAsync(connection, LastConfirmations, teamSpaceId, FileMemoryJournal.Tail, cancellationToken).ConfigureAwait(false);
        return StoredMemoryLines.MemoryOf(discarded.Concat(confirmed), skipped);
    }

    private static Task<List<string>> LinesAsync(NpgsqlConnection connection, string query, TeamSpaceId teamSpaceId, long most, CancellationToken cancellationToken) =>
        PostgresStateDatabase.RowsAsync(connection, null, query, row => row.GetString(0), cancellationToken, ("@team", teamSpaceId.Value), ("@most", most));
}
