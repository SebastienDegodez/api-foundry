using System.Text;
using System.Text.Json;
using Dapper;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The memory journal of every team space in the SQLite database of the instance (E4.2, PRD H1, PRD of the portal §12):
/// one row of <c>team_memory</c> per confirmation or discard for good, holding the very JSON line the file mode appends
/// (<see cref="FileMemoryJournal"/>), in position order, never rewritten, so that both modes read the same, with the same
/// bounds: only the confirmations of the last <see cref="FileMemoryJournal.Tail"/> bytes are read; the discards hold at
/// most <see cref="FileMemoryJournal.MostDiscards"/> bytes, a discard beyond them refused (<see cref="TeamMemoryFullException"/>)
/// rather than another one forgotten, its room measured and the row added in one transaction that holds the database's
/// write lock. A row is counted as its line and its end of line, as in the file. A row it cannot read, or whose field or
/// value is out of bounds, is skipped and reported to <c>skipped</c>. A team space reads only its own rows (§11 Isolation).
/// </summary>
public sealed class SqliteMemoryJournal : IMemoryJournalGateway
{
    private const string Insert = "INSERT INTO team_memory (team_space, discarded, line) VALUES (@team, @discarded, @line)";

    /// <summary>The discards of a team space whose lines, counted from the first, fit in the bound.</summary>
    private const string FirstDiscards =
        "SELECT line FROM (SELECT position, line, SUM(length(CAST(line AS BLOB)) + 1) OVER (ORDER BY position) AS size FROM team_memory "
        + "WHERE team_space = @team AND discarded = 1) WHERE size <= @most ORDER BY position";

    /// <summary>The confirmations of a team space whose lines, counted from the last, fit in the bound.</summary>
    private const string LastConfirmations =
        "SELECT line FROM (SELECT position, line, SUM(length(CAST(line AS BLOB)) + 1) OVER (ORDER BY position DESC) AS size FROM team_memory "
        + "WHERE team_space = @team AND discarded = 0) WHERE size <= @most ORDER BY position";

    private readonly SqliteStateDatabase database;
    private readonly TimeProvider time;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="time">The clock each entry is stamped with.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteMemoryJournal(SqliteStateDatabase database, TimeProvider? time = null, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.time = time ?? TimeProvider.System;
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Record(TeamSpaceId teamSpaceId, MemoryEntry entry, string author)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(entry);
        string line = JsonSerializer.Serialize(MemoryLine.Of(entry, author, time.GetUtcNow()), MemoryLineJson.Default.MemoryLine);
        using var connection = database.Open();
        if (entry.Verdict != MemoryVerdict.Discarded)
        {
            connection.Execute(Insert, new { team = teamSpaceId.Value, discarded = 0, line });
            return;
        }

        using var transaction = connection.BeginTransaction();
        var held = connection.QuerySingle<long>(
            "SELECT COALESCE(SUM(length(CAST(line AS BLOB)) + 1), 0) FROM team_memory WHERE team_space = @team AND discarded = 1",
            new { team = teamSpaceId.Value }, transaction);
        if (held + Encoding.UTF8.GetByteCount(line) + 1 > FileMemoryJournal.MostDiscards)
        {
            throw new TeamMemoryFullException(teamSpaceId);
        }

        SqliteStateDatabase.Write(transaction, Insert, ("@team", teamSpaceId.Value), ("@discarded", 1), ("@line", line));
        transaction.Commit();
    }

    public TeamMemory Memory(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        var discarded = connection.Query<string>(FirstDiscards, new { team = teamSpaceId.Value, most = FileMemoryJournal.MostDiscards });
        var confirmed = connection.Query<string>(LastConfirmations, new { team = teamSpaceId.Value, most = FileMemoryJournal.Tail });
        return new TeamMemory(new ValueList<MemoryEntry>([.. discarded.Concat(confirmed).Select(Entry).OfType<MemoryEntry>()]));
    }

    private MemoryEntry? Entry(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, MemoryLineJson.Default.MemoryLine)?.Entry()
                // Stryker disable once String : exception message, the row is skipped and the text only goes to the log
                ?? throw new FormatException("A field or a value out of the bounds of the memory");
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped("Skipped an unreadable entry of the memory journal of the database: " + unreadable.GetType().Name);
            return null;
        }
    }
}
