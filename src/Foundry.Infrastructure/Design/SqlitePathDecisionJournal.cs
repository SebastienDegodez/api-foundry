using System.Text.Json;
using Dapper;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Application.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The path decisions of every team space in the SQLite database of the instance (E2.12, PRD §11 Audit, PRD of the portal
/// §12): one row of <c>path_decisions</c> per decision, holding the very JSON line the file mode appends
/// (<see cref="FilePathDecisionJournal"/>), in position order, never rewritten, so that both modes read the same. A row it
/// cannot read (a decision a later version wrote) is skipped and reported to <c>skipped</c>. A team space reads only its
/// own rows (§11 Isolation).
/// </summary>
public sealed class SqlitePathDecisionJournal : IPathDecisionJournalGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqlitePathDecisionJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Record(TeamSpaceId teamSpaceId, PathPatternDecided decided)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        // Typed: Dapper.AOT does not see the JSON source generator's types, and would leave an untyped value to reflection.
        string line = JsonSerializer.Serialize(PathDecisionLine.Of(decided), PathDecisionLineJson.Default.PathDecisionLine);
        using var connection = database.Open();
        connection.Execute("INSERT INTO path_decisions (team_space, line) VALUES (@team, @line)", new { team = teamSpaceId.Value, line });
    }

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return [.. connection.Query<string>("SELECT line FROM path_decisions WHERE team_space = @team ORDER BY position", new { team = teamSpaceId.Value })
            .Select(Decided).OfType<PathPatternDecided>()];
    }

    private PathPatternDecided? Decided(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, PathDecisionLineJson.Default.PathDecisionLine)?.Decided();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable path decision of the database: " + unreadable.Message));
            return null;
        }
    }
}
