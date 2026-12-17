using System.Text.Json;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Npgsql;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI calls of every team space in the PostgreSQL database every replica shares (PRD §11 Audit, §11 Isolation, PRD of
/// the portal §12, #618): one row of <c>ai_calls</c> per call, holding the very JSON line the file mode appends
/// (<see cref="FileAiUsageJournal"/>) and the time it was kept, in position order. Bounded as in the other modes: the rows
/// of a team space form slices; a call that finds its slice beyond <see cref="FileAiUsageJournal.LargestFile"/> bytes starts
/// the next one and deletes the slice before the full one, in one transaction under the advisory lock of the AI calls of
/// its team space (design D4), so that two replicas never start two slices at once. Only the rows kept since the time asked
/// are read; a row it cannot read is skipped and reported to <c>skipped</c>. A call that cannot be kept, or a journal that
/// cannot be read, is reported and answered false, never an error. A team space reads only its own rows; the team spaces
/// with a journal are those with a row, at most <see cref="FileAiUsageJournal.Spaces"/>.
/// </summary>
internal sealed class PostgresAiUsageJournal : IAiUsageJournalGateway
{
    private const string LastSlice = "SELECT COALESCE(MAX(slice), 0)::bigint FROM ai_calls WHERE team_space = @team";
    private const string HeldBySlice = "SELECT COALESCE(SUM(octet_length(line) + 1), 0)::bigint FROM ai_calls WHERE team_space = @team AND slice = @slice";
    private const string DeleteOlder = "DELETE FROM ai_calls WHERE team_space = @team AND slice < @slice";
    private const string InsertCall = "INSERT INTO ai_calls (team_space, slice, kept_at, line) VALUES (@team, @slice, @keptAt, @line)";
    private const string CallsSince = "SELECT line FROM ai_calls WHERE team_space = @team AND kept_at >= @since ORDER BY position";
    private const string SpacesQuery = "SELECT team_space FROM ai_calls GROUP BY team_space ORDER BY team_space COLLATE \"C\" LIMIT @spaces";

    private readonly PostgresStateDatabase database;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock the calls are stamped with.</param>
    /// <param name="skipped">Told why a row was skipped or a call not kept; a warning on the standard error by default.</param>
    public PostgresAiUsageJournal(PostgresStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(call);
        try
        {
            var kept = AiCallLine.Of(time.GetUtcNow(), call);
            var line = JsonSerializer.Serialize(kept, AiCallLineJson.Default.AiCallLine);
            await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await PostgresStateDatabase.LockAsync(transaction, PostgresLockKinds.AiCalls, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
            var slice = await NumberAsync(transaction, LastSlice, cancellationToken, ("@team", teamSpaceId.Value)).ConfigureAwait(false);
            var held = await NumberAsync(transaction, HeldBySlice, cancellationToken, ("@team", teamSpaceId.Value), ("@slice", slice)).ConfigureAwait(false);
            if (held > FileAiUsageJournal.LargestFile)
            {
                await PostgresStateDatabase.ExecuteInTransactionAsync(transaction, DeleteOlder, cancellationToken, ("@team", teamSpaceId.Value), ("@slice", slice)).ConfigureAwait(false);
                slice++;
            }

            await PostgresStateDatabase.ExecuteInTransactionAsync(transaction, InsertCall, cancellationToken,
                ("@team", teamSpaceId.Value), ("@slice", slice), ("@keptAt", StoreFiles.Instant(kept.At).UtcTicks), ("@line", line)).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception failed) when (failed is NpgsqlException or JsonException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot keep a call in the AI usage journal of the database: " + failed.GetType().Name);
            return false;
        }
    }

    public async ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reader);
        try
        {
            await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
            var lines = await PostgresStateDatabase.RowsAsync(connection, null, CallsSince, row => row.GetString(0), cancellationToken,
                ("@team", teamSpaceId.Value), ("@since", since.UtcTicks)).ConfigureAwait(false);
            foreach (var entry in lines.Select(line => Entry(teamSpaceId, line)).OfType<AiCallEntry>().Where(entry => entry.At >= since))
            {
                reader(entry);
            }

            return true;
        }
        catch (NpgsqlException unreadable)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot read the AI usage journal of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return false;
        }
    }

    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var names = await PostgresStateDatabase.RowsAsync(connection, null, SpacesQuery, row => row.GetString(0), cancellationToken,
            ("@spaces", FileAiUsageJournal.Spaces)).ConfigureAwait(false);
        return [.. names.Where(TeamSpaceId.IsTeamSpace).Select(name => new TeamSpaceId(name))];
    }

    private static async Task<long> NumberAsync(NpgsqlTransaction transaction, string query, CancellationToken cancellationToken, params (string Name, object Value)[] parameters) =>
        (await PostgresStateDatabase.RowsAsync(transaction.Connection!, transaction, query, row => row.GetInt64(0), cancellationToken, parameters).ConfigureAwait(false))[0];

    private AiCallEntry? Entry(TeamSpaceId teamSpaceId, string line) =>
        StoredRows.ReadOrSkip(line, text => JsonSerializer.Deserialize(text, AiCallLineJson.Default.AiCallLine)?.Entry(teamSpaceId), skipped,
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            "Skipped an unreadable call of the AI usage journal of the database: ");
}
