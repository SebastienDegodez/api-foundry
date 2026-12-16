using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The delivered examples journal of every team space in the PostgreSQL database of the instance (FR-104, PRD §11 Audit,
/// PRD of the portal §12), shared by every replica: one row of <c>delivered_examples</c> per opening or settlement, holding
/// the very JSON line the file mode appends (<see cref="FileDeliveredExamplesJournal"/>) as <c>text</c>, in position order,
/// never rewritten, so that the three modes read the same. A settlement row names its pull request, unique within its team
/// space: when two replicas settle the same pull request at once, the unique index keeps the first and the other is told
/// it was not kept, the check and the write being one statement. A row it cannot read (written by a later version) is
/// skipped and reported to <c>skipped</c>. No row holds a value of an example (NFR-02). A team space reads only its own
/// rows (§11 Isolation).
/// </summary>
internal sealed class PostgresDeliveredExamplesJournal : IDeliveredExamplesJournalGateway
{
    private const string InsertQuery = "INSERT INTO delivered_examples (team_space, line) VALUES (@team, @line)";

    private const string SettleQuery =
        "INSERT INTO delivered_examples (team_space, settled_address, line) VALUES (@team, @address, @line) "
        + "ON CONFLICT (team_space, settled_address) DO NOTHING";

    private const string JournalQuery = "SELECT line FROM delivered_examples WHERE team_space = @team ORDER BY position";
    private const string TeamSpacesQuery = "SELECT team_space FROM delivered_examples GROUP BY team_space ORDER BY team_space COLLATE \"C\"";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public PostgresDeliveredExamplesJournal(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ExamplePullRequestOpened opened, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(opened);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@line", DeliveredExampleLine.TextOf(opened))).ConfigureAwait(false);
    }

    public async ValueTask<bool> SettleAsync(TeamSpaceId teamSpaceId, PullRequestSettled settled, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(settled);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return await PostgresStateDatabase.ExecuteAsync(connection, SettleQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@address", settled.Address.Value), ("@line", DeliveredExampleLine.TextOf(settled))).ConfigureAwait(false) == 1;
    }

    public async ValueTask<ExampleDeliveries> JournalAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var lines = await PostgresStateDatabase.RowsAsync(connection, null, JournalQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return DeliveredExampleLine.Deliveries(lines.Select(line =>
            StoredRows.ReadOrSkip(line, DeliveredExampleLine.Read, skipped, "Skipped an unreadable line of the delivered examples journal of the database: ")).OfType<object>());
    }

    /// <summary>The team spaces that hold a journal, in ordinal order.</summary>
    public async ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var names = await PostgresStateDatabase.RowsAsync(connection, null, TeamSpacesQuery, reader => reader.GetString(0), cancellationToken).ConfigureAwait(false);
        return [.. names.Select(name => new TeamSpaceId(name))];
    }
}
