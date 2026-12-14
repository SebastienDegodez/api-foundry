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
    private const string InsertQuery = "INSERT INTO path_decisions (team_space, line) VALUES (@team, @line)";
    private const string DecisionsQuery = "SELECT line FROM path_decisions WHERE team_space = @team ORDER BY position";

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
        using var connection = database.Open();
        connection.Execute(InsertQuery, new { team = teamSpaceId.Value, line = LineOf(decided) });
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, PathPatternDecided decided, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        await using var connection = await database.OpenAsync(cancellationToken);
        await SqliteStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken, ("@team", teamSpaceId.Value), ("@line", LineOf(decided)));
    }

    public IReadOnlyList<PathPatternDecided> Decisions(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return DecidedLines(connection.Query<string>(DecisionsQuery, new { team = teamSpaceId.Value }));
    }

    public async ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        return DecidedLines(await SqliteStateDatabase.RowsAsync(connection, null, DecisionsQuery, reader => reader.GetString(0), cancellationToken, ("@team", teamSpaceId.Value)));
    }

    /// <summary>The line the row holds for the decision: the JSON the file mode appends, typed for the source generator.</summary>
    private static string LineOf(PathPatternDecided decided) =>
        // Typed: Dapper.AOT does not see the JSON source generator's types, and would leave an untyped value to reflection.
        JsonSerializer.Serialize(PathDecisionLine.Of(decided), PathDecisionLineJson.Default.PathDecisionLine);

    /// <summary>The decisions of the lines, those it cannot read left out, in the order the rows hold them.</summary>
    private List<PathPatternDecided> DecidedLines(IEnumerable<string> lines) =>
        [.. lines.Select(line => Decided(line)).OfType<PathPatternDecided>()];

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
