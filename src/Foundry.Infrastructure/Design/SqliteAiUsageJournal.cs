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
            var slice = connection.QuerySingle<long>("SELECT COALESCE(MAX(slice), 0) FROM ai_calls WHERE team_space = @team", new { team = teamSpaceId.Value }, transaction);
            var held = connection.QuerySingle<long>(
                "SELECT COALESCE(SUM(length(CAST(line AS BLOB)) + 1), 0) FROM ai_calls WHERE team_space = @team AND slice = @slice",
                new { team = teamSpaceId.Value, slice }, transaction);
            if (held > FileAiUsageJournal.LargestFile)
            {
                SqliteStateDatabase.Write(transaction, "DELETE FROM ai_calls WHERE team_space = @team AND slice < @slice", ("@team", teamSpaceId.Value), ("@slice", slice));
                slice++;
            }

            SqliteStateDatabase.Write(transaction, "INSERT INTO ai_calls (team_space, slice, kept_at, line) VALUES (@team, @slice, @keptAt, @line)",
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
            command.CommandText = "SELECT line FROM ai_calls WHERE team_space = @team AND kept_at >= @since ORDER BY position";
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
        return [.. connection.Query<string>("SELECT DISTINCT team_space FROM ai_calls ORDER BY team_space LIMIT @spaces", new { spaces = FileAiUsageJournal.Spaces })
            .Where(TeamSpaceId.IsTeamSpace)
            .Select(name => new TeamSpaceId(name))];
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
