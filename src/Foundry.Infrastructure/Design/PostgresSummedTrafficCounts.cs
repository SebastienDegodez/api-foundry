using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The sum of the traffic counts of every replica of each team space in the PostgreSQL database of the instance (FR-102,
/// FR-103, PRD of the portal §12): one row of <c>summed_traffic_counts</c> per team space, holding the very JSON document the
/// file mode writes (<see cref="FileSummedTrafficCounts"/>) as <c>text</c>, replaced by the pass of the projection in one
/// statement, so that a reader on any replica sees the former sum or the next one whole. A document it cannot read counts
/// as no sum and is reported to <c>skipped</c>.
/// </summary>
internal sealed class PostgresSummedTrafficCounts : ISummedTrafficCountsGateway
{
    private const string ReadQuery = "SELECT document FROM summed_traffic_counts WHERE team_space = @team";
    private const string WriteQuery =
        "INSERT INTO summed_traffic_counts (team_space, document) VALUES (@team, @document) ON CONFLICT (team_space) DO UPDATE SET document = excluded.document";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public PostgresSummedTrafficCounts(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask<SummedTrafficCounts?> ReadAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await PostgresStateDatabase.RowsAsync(connection, null, ReadQuery, row => row.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return documents.SingleOrDefault() is { } document
            ? StoredRows.ReadOrSkip(document, StoredTrafficSum.SumOf, skipped, "Ignored unreadable summed traffic counts of the database: ")
            : null;
    }

    public async ValueTask WriteAsync(TeamSpaceId teamSpaceId, SummedTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(counts);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, WriteQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@document", StoredTrafficSum.TextOf(counts))).ConfigureAwait(false);
    }
}
