using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The path decisions of every team space in the PostgreSQL database of the instance (E2.12, PRD §11 Audit, PRD of the
/// portal §12), shared by every replica: one row of <c>path_decisions</c> per decision, holding the very JSON line the file
/// mode appends (<see cref="FilePathDecisionJournal"/>) as <c>text</c>, in position order, never rewritten, so that the
/// three modes read the same. An append takes no lock: no reading resumes from a position (design D4). A row it cannot
/// read (a decision a later version wrote) is skipped and reported to <c>skipped</c>. A team space reads only its own rows
/// (§11 Isolation).
/// </summary>
internal sealed class PostgresPathDecisionJournal : IPathDecisionJournalGateway
{
    private const string InsertQuery = "INSERT INTO path_decisions (team_space, line) VALUES (@team, @line)";
    private const string DecisionsQuery = "SELECT line FROM path_decisions WHERE team_space = @team ORDER BY position";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public PostgresPathDecisionJournal(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, PathPatternDecided decided, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@line", PathDecisionLine.TextOf(decided))).ConfigureAwait(false);
    }

    public async ValueTask<IReadOnlyList<PathPatternDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var lines = await PostgresStateDatabase.RowsAsync(connection, null, DecisionsQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return [.. lines.Select(line => StoredRows.ReadOrSkip(line, PathDecisionLine.DecidedOf, skipped, "Skipped an unreadable path decision of the database: "))
            .OfType<PathPatternDecided>()];
    }
}
