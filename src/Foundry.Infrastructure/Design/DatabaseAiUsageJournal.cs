using System.Data.Common;
using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI calls of every team space in the database of the instance's state, SQLite or PostgreSQL (PRD §11 Audit, §11
/// Isolation, PRD of the portal §12, #617, #618): one row of <c>ai_calls</c> per call, holding the very JSON line the file
/// mode appends (<see cref="FileAiUsageJournal"/>, its input, model and skill cut to the same bounds) and the time it was
/// kept, in position order. Bounded as the files are: the rows of a team space form slices; a call that finds its slice
/// beyond <see cref="FileAiUsageJournal.LargestFile"/> bytes starts the next one and deletes the slice before the full one,
/// in one transaction that holds the AI calls of its team space (<see cref="IStateDatabase.HoldAsync"/>), so a team space
/// keeps at most twice that and two replicas never start two slices at once. Only the rows kept since the time asked are
/// read and handed over; a row it cannot read is skipped and reported to <c>skipped</c>. A call that cannot be kept, or a
/// journal that cannot be read, is reported and answered false, never an error. A team space reads only its own rows; the
/// team spaces with a journal are those with a row, at most <see cref="FileAiUsageJournal.Spaces"/>.
/// </summary>
internal sealed class DatabaseAiUsageJournal : IAiUsageJournalGateway
{
    private const string LastSlice = "SELECT CAST(COALESCE(MAX(slice), 0) AS bigint) FROM ai_calls WHERE team_space = @team";
    private const string DeleteOlder = "DELETE FROM ai_calls WHERE team_space = @team AND slice < @slice";
    private const string InsertCall = "INSERT INTO ai_calls (team_space, slice, kept_at, line) VALUES (@team, @slice, @keptAt, @line)";
    private const string CallsSince = "SELECT line FROM ai_calls WHERE team_space = @team AND kept_at >= @since ORDER BY position";
    private const string SpacesQuery = "SELECT team_space FROM ai_calls GROUP BY team_space ORDER BY team_space LIMIT @spaces";

    private readonly IStateDatabase database;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;
    private readonly string heldBySlice;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock the calls are stamped with.</param>
    /// <param name="skipped">Told why a row was skipped or a call not kept; a warning on the standard error by default.</param>
    public DatabaseAiUsageJournal(IStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
        heldBySlice = "SELECT CAST(COALESCE(SUM(" + database.BytesOf("line") + " + 1), 0) AS bigint) FROM ai_calls WHERE team_space = @team AND slice = @slice";
    }

    /// <summary>Keeps the call in its slice, the next one started when it is full, in one transaction.</summary>
    public async ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(call);
        try
        {
            var kept = AiCallLine.Of(time.GetUtcNow(), call);
            var line = JsonSerializer.Serialize(kept, AiCallLineJson.Default.AiCallLine);
            await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await database.HoldAsync(transaction, PostgresLockKinds.AiCalls, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
            var slice = await StateCommands.NumberAsync(connection, transaction, LastSlice, cancellationToken, ("@team", teamSpaceId.Value)).ConfigureAwait(false);
            if (await StateCommands.NumberAsync(connection, transaction, heldBySlice, cancellationToken, ("@team", teamSpaceId.Value), ("@slice", slice)).ConfigureAwait(false)
                > FileAiUsageJournal.LargestFile)
            {
                await StateCommands.ExecuteAsync(connection, transaction, DeleteOlder, cancellationToken, ("@team", teamSpaceId.Value), ("@slice", slice)).ConfigureAwait(false);
                slice++;
            }

            await StateCommands.ExecuteAsync(connection, transaction, InsertCall, cancellationToken,
                ("@team", teamSpaceId.Value), ("@slice", slice), ("@keptAt", StoreFiles.Instant(kept.At).UtcTicks), ("@line", line)).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception failed) when (failed is DbException or JsonException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot keep a call in the AI usage journal of the database: " + failed.GetType().Name);
            return false;
        }
    }

    /// <summary>Gives the reader the rows kept since this time, in position order; false when the database cannot be read.</summary>
    public async ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reader);
        try
        {
            await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            var lines = await StateCommands.TextsAsync(connection, null, CallsSince, cancellationToken,
                ("@team", teamSpaceId.Value), ("@since", since.UtcTicks)).ConfigureAwait(false);
            foreach (var entry in lines.Select(line => EntryOrSkipped(teamSpaceId, line)).OfType<AiCallEntry>().Where(entry => entry.At >= since))
            {
                reader(entry);
            }

            return true;
        }
        catch (DbException unreadable)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot read the AI usage journal of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return false;
        }
    }

    /// <summary>The team spaces with a row, at most <see cref="FileAiUsageJournal.Spaces"/>.</summary>
    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var names = await StateCommands.TextsAsync(connection, null, SpacesQuery, cancellationToken, ("@spaces", (long)FileAiUsageJournal.Spaces)).ConfigureAwait(false);
        return [.. names.Where(TeamSpaceId.IsTeamSpace).Select(name => new TeamSpaceId(name)).OrderBy(space => space.Value, StringComparer.Ordinal)];
    }

    private AiCallEntry? EntryOrSkipped(TeamSpaceId teamSpaceId, string line) =>
        StoredRows.ReadOrSkip(line, text => JsonSerializer.Deserialize(text, AiCallLineJson.Default.AiCallLine)?.Entry(teamSpaceId), skipped,
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            "Skipped an unreadable call of the AI usage journal of the database: ");
}
