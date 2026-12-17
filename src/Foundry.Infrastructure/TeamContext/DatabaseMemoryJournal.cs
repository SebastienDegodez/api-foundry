using Foundry.Application.TeamSpace;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The memory journal of every team space in the database of the instance's state, SQLite or PostgreSQL (E4.2, PRD H1, PRD
/// of the portal §12, #617, #618): one row of <c>team_memory</c> per confirmation or discard for good, holding the very JSON
/// line the file mode appends (<see cref="FileMemoryJournal"/>), in position order, never rewritten, so that every mode
/// reads the same, with the same bounds: only the confirmations of the last <see cref="FileMemoryJournal.Tail"/> bytes are
/// read; the discards hold at most <see cref="FileMemoryJournal.MostDiscards"/> bytes, a discard beyond them refused
/// (<see cref="TeamMemoryFullException"/>) rather than another one forgotten. Its room is measured and the row added in one
/// transaction that holds the memory of its team space (<see cref="IStateDatabase.HoldAsync"/>): two replicas discarding
/// at once never pass the bound together. A row is counted as its line and its end of line, as in the file. A row it
/// cannot read, or whose field or value is out of bounds, is skipped and reported to <c>skipped</c>. A team space reads
/// only its own rows (§11 Isolation).
/// </summary>
internal sealed class DatabaseMemoryJournal : IMemoryJournalGateway
{
    private const string Insert = "INSERT INTO team_memory (team_space, discarded, line) VALUES (@team, @discarded, @line)";

    private readonly IStateDatabase database;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;
    private readonly string firstDiscards;
    private readonly string heldDiscards;
    private readonly string lastConfirmations;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock each entry is stamped with.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public DatabaseMemoryJournal(IStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
        var size = database.BytesOf("line") + " + 1";
        // The discards of a team space whose lines, counted from the first, fit in the bound.
        firstDiscards = "SELECT line FROM (SELECT position, line, SUM(" + size + ") OVER (ORDER BY position) AS size FROM team_memory "
            + "WHERE team_space = @team AND discarded = @discarded) AS kept WHERE size <= @most ORDER BY position";
        // The bytes the discards of a team space hold, each line counted with its end of line.
        heldDiscards = "SELECT CAST(COALESCE(SUM(" + size + "), 0) AS bigint) FROM team_memory WHERE team_space = @team AND discarded = @discarded";
        // The confirmations of a team space whose lines, counted from the last, fit in the bound.
        lastConfirmations = "SELECT line FROM (SELECT position, line, SUM(" + size + ") OVER (ORDER BY position DESC) AS size FROM team_memory "
            + "WHERE team_space = @team AND discarded = @discarded) AS kept WHERE size <= @most ORDER BY position";
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, MemoryEntry entry, string author, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(entry);
        var line = StoredMemoryLines.LineOf(entry, author, time.GetUtcNow());
        var discarded = entry.Verdict == MemoryVerdict.Discarded;
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        if (discarded)
        {
            await database.HoldAsync(transaction, PostgresLockKinds.TeamMemory, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
            StoredMemoryLines.RefuseBeyondTheRoom(teamSpaceId, await StateCommands.NumberAsync(connection, transaction, heldDiscards, cancellationToken,
                ("@team", teamSpaceId.Value), ("@discarded", true)).ConfigureAwait(false), line);
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken,
            ("@team", teamSpaceId.Value), ("@discarded", discarded), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The discards that fit in their room, then the confirmations of the tail.</summary>
    public async ValueTask<TeamMemory> MemoryAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var discarded = await StateCommands.TextsAsync(connection, null, firstDiscards, cancellationToken,
            ("@team", teamSpaceId.Value), ("@discarded", true), ("@most", (long)FileMemoryJournal.MostDiscards)).ConfigureAwait(false);
        var confirmed = await StateCommands.TextsAsync(connection, null, lastConfirmations, cancellationToken,
            ("@team", teamSpaceId.Value), ("@discarded", false), ("@most", (long)FileMemoryJournal.Tail)).ConfigureAwait(false);
        return StoredMemoryLines.MemoryOf(discarded.Concat(confirmed), skipped);
    }
}
