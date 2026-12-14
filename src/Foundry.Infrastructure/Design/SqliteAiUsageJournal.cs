using System.Globalization;
using System.Text.Json;
using Dapper;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The AI calls of every team space in the SQLite database of the instance (PRD §11 Audit, §11 Isolation, PRD of the
/// portal §12): one row of <c>ai_calls</c> per call, holding the very JSON line the file mode appends
/// (<see cref="FileAiUsageJournal"/>, its input, model and skill cut to the same bounds) and the time it was kept, in
/// position order. Bounded as the files are: the rows of a team space form slices; a call that finds its slice beyond
/// <see cref="FileAiUsageJournal.LargestFile"/> bytes starts the next one and deletes the slice before the full one, in one
/// transaction that holds the database's write lock, so a team space keeps at most twice that. Read one row at a time and
/// handed over at once, only those kept since the time asked; a row it cannot read is skipped and reported to
/// <c>skipped</c>. A call that cannot be kept, or a journal that cannot be read, is reported and answered false, never an
/// error. A team space reads only its own rows; the team spaces with a journal are those with a row, at most
/// <see cref="FileAiUsageJournal.Spaces"/>.
/// </summary>
public sealed class SqliteAiUsageJournal : IAiUsageJournalGateway
{
    private const string LastSlice = "SELECT COALESCE(MAX(slice), 0) FROM ai_calls WHERE team_space = @team";
    private const string HeldBySlice = "SELECT COALESCE(SUM(length(CAST(line AS BLOB)) + 1), 0) FROM ai_calls WHERE team_space = @team AND slice = @slice";
    private const string DeleteOlder = "DELETE FROM ai_calls WHERE team_space = @team AND slice < @slice";
    private const string InsertCall = "INSERT INTO ai_calls (team_space, slice, kept_at, line) VALUES (@team, @slice, @keptAt, @line)";
    private const string CallsSince = "SELECT line FROM ai_calls WHERE team_space = @team AND kept_at >= @since ORDER BY position";
    private const string SpacesQuery = "SELECT DISTINCT team_space FROM ai_calls ORDER BY team_space LIMIT @spaces";

    private readonly SqliteStateDatabase database;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock the calls are stamped with.</param>
    /// <param name="skipped">Told why a row was skipped or a call not kept; a warning on the standard error by default.</param>
    public SqliteAiUsageJournal(SqliteStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public bool Record(TeamSpaceId teamSpaceId, AiCalled call)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(call);
        try
        {
            var kept = AiCallLine.Of(time.GetUtcNow(), call);
            var line = JsonSerializer.Serialize(kept, AiCallLineJson.Default.AiCallLine);
            using var connection = database.Open();
            using var transaction = connection.BeginTransaction();
            var slice = connection.QuerySingle<long>(LastSlice, new { team = teamSpaceId.Value }, transaction);
            var held = connection.QuerySingle<long>(HeldBySlice, new { team = teamSpaceId.Value, slice }, transaction);
            if (held > FileAiUsageJournal.LargestFile)
            {
                SqliteStateDatabase.Write(transaction, DeleteOlder, ("@team", teamSpaceId.Value), ("@slice", slice));
                slice++;
            }

            SqliteStateDatabase.Write(transaction, InsertCall,
                ("@team", teamSpaceId.Value), ("@slice", slice), ("@keptAt", StoreFiles.Instant(kept.At).UtcTicks), ("@line", line));
            transaction.Commit();
            return true;
        }
        catch (Exception failed) when (failed is SqliteException or JsonException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot keep a call in the AI usage journal of the database: " + failed.GetType().Name);
            return false;
        }
    }

    public bool Read(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reader);
        try
        {
            using var connection = database.Open();
            using var command = connection.CreateCommand();
            command.CommandText = CallsSince;
            command.Parameters.AddWithValue("@team", teamSpaceId.Value);
            command.Parameters.AddWithValue("@since", since.UtcTicks);
            using var rows = command.ExecuteReader();
            while (rows.Read())
            {
                if (Entry(teamSpaceId, rows.GetString(0)) is { } entry && entry.At >= since)
                {
                    reader(entry);
                }
            }

            return true;
        }
        catch (SqliteException unreadable)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot read the AI usage journal of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return false;
        }
    }

    public IReadOnlyList<TeamSpaceId> TeamSpaces()
    {
        using var connection = database.Open();
        return SpacesOf(connection.Query<string>(SpacesQuery, new { spaces = FileAiUsageJournal.Spaces }));
    }

    /// <summary>
    /// The async twin of <see cref="Record"/>: the same slices and row, in one transaction, through the ADO.NET asynchronous
    /// API (Dapper.AOT does not take a command definition with a token).
    /// </summary>
    public async ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, AiCalled call, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(call);
        try
        {
            var kept = AiCallLine.Of(time.GetUtcNow(), call);
            var line = JsonSerializer.Serialize(kept, AiCallLineJson.Default.AiCallLine);
            await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            var slice = await NumberAsync(transaction, LastSlice, cancellationToken, ("@team", teamSpaceId.Value)).ConfigureAwait(false);
            var held = await NumberAsync(transaction, HeldBySlice, cancellationToken, ("@team", teamSpaceId.Value), ("@slice", slice)).ConfigureAwait(false);
            if (held > FileAiUsageJournal.LargestFile)
            {
                await SqliteStateDatabase.WriteAsync(transaction, DeleteOlder, cancellationToken, ("@team", teamSpaceId.Value), ("@slice", slice)).ConfigureAwait(false);
                slice++;
            }

            await SqliteStateDatabase.WriteAsync(transaction, InsertCall, cancellationToken,
                ("@team", teamSpaceId.Value), ("@slice", slice), ("@keptAt", StoreFiles.Instant(kept.At).UtcTicks), ("@line", line)).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception failed) when (failed is SqliteException or JsonException or ArgumentException or InvalidOperationException)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot keep a call in the AI usage journal of the database: " + failed.GetType().Name);
            return false;
        }
    }

    /// <summary>The async twin of <see cref="Read"/>: the same rows, handed over one at a time as they are read.</summary>
    public async ValueTask<bool> ReadAsync(TeamSpaceId teamSpaceId, DateTimeOffset since, Action<AiCallEntry> reader, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reader);
        try
        {
            await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = CallsSince;
            command.Parameters.AddWithValue("@team", teamSpaceId.Value);
            command.Parameters.AddWithValue("@since", since.UtcTicks);
            await using var rows = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await rows.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (Entry(teamSpaceId, rows.GetString(0)) is { } entry && entry.At >= since)
                {
                    reader(entry);
                }
            }

            return true;
        }
        catch (SqliteException unreadable)
        {
            // Stryker disable once String : log text; the answer false is the tested contract
            skipped("Cannot read the AI usage journal of " + teamSpaceId.Value + " in the database: " + unreadable.GetType().Name);
            return false;
        }
    }

    /// <summary>The async twin of <see cref="TeamSpaces"/>.</summary>
    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = SpacesQuery;
        command.Parameters.AddWithValue("@spaces", FileAiUsageJournal.Spaces);
        await using var rows = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        var names = new List<string>();
        while (await rows.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            names.Add(rows.GetString(0));
        }

        return SpacesOf(names);
    }

    private static List<TeamSpaceId> SpacesOf(IEnumerable<string> names) =>
        [.. names.Where(TeamSpaceId.IsTeamSpace).Select(name => new TeamSpaceId(name))];

    private static async Task<long> NumberAsync(SqliteTransaction transaction, string query, CancellationToken cancellationToken, params (string Name, object Value)[] parameters)
    {
        await using var command = transaction.Connection!.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = query;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false), CultureInfo.InvariantCulture);
    }

    private AiCallEntry? Entry(TeamSpaceId teamSpaceId, string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, AiCallLineJson.Default.AiCallLine)?.Entry(teamSpaceId);
        }
        catch (Exception unreadable) when (unreadable is JsonException or FormatException or ArgumentException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped("Skipped an unreadable call of the AI usage journal of the database: " + unreadable.GetType().Name);
            return null;
        }
    }
}
