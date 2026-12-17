using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The traffic counts of each replica and start of every team space in the PostgreSQL database of the instance (FR-102,
/// FR-103, PRD of the portal §12): one row of <c>replica_traffic_counts</c> per replica and team space, holding the very JSON
/// document the file mode writes (<see cref="FileReplicaTrafficCounts"/>) as <c>text</c>. Each replica writes only its own
/// rows, so no save waits on another replica; the pass of the projection reads them all to sum them. Names and numbers
/// only, never a value of the traffic (NFR-02). A document it cannot read is ignored and reported to <c>skipped</c>.
/// </summary>
internal sealed class PostgresReplicaTrafficCounts : IReplicaTrafficCountsRepository
{
    private const string FindQuery = "SELECT document FROM replica_traffic_counts WHERE team_space = @team AND replica = @replica";
    private const string AllInQuery = "SELECT document FROM replica_traffic_counts WHERE team_space = @team ORDER BY (replica || '.json') COLLATE \"C\"";
    private const string TeamSpacesQuery = "SELECT team_space FROM replica_traffic_counts UNION SELECT team_space FROM summed_traffic_counts";
    private const string SaveQuery =
        "INSERT INTO replica_traffic_counts (team_space, replica, document) VALUES (@team, @replica, @document) "
        + "ON CONFLICT (team_space, replica) DO UPDATE SET document = excluded.document";
    private const string RemoveQuery = "DELETE FROM replica_traffic_counts WHERE team_space = @team AND replica = @replica";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public PostgresReplicaTrafficCounts(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask<ReplicaTrafficCounts?> FindAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(replica);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await PostgresStateDatabase.RowsAsync(connection, null, FindQuery, row => row.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@replica", replica.Value)).ConfigureAwait(false);
        return documents.SingleOrDefault() is { } document ? Recalled(teamSpaceId, document) : null;
    }

    public async ValueTask<IReadOnlyList<ReplicaTrafficCounts>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await PostgresStateDatabase.RowsAsync(connection, null, AllInQuery, row => row.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        return [.. documents.Select(document => Recalled(teamSpaceId, document)).OfType<ReplicaTrafficCounts>()];
    }

    /// <summary>
    /// The team spaces some replica kept counts for, also once all their counts were removed while their sum stays: the next
    /// pass sums them again and empties a sum whose counts all expired.
    /// </summary>
    public async ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var teams = await PostgresStateDatabase.RowsAsync(connection, null, TeamSpacesQuery, row => row.GetString(0), cancellationToken).ConfigureAwait(false);
        return teams.Select(team => new TeamSpaceId(team)).ToHashSet();
    }

    public async ValueTask SaveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, SaveQuery, cancellationToken,
            ("@team", teamSpaceId.Value), ("@replica", stored.Replica), ("@document", stored.Text())).ConfigureAwait(false);
    }

    public async ValueTask RemoveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, RemoveQuery, cancellationToken, ("@team", teamSpaceId.Value), ("@replica", stored.Replica)).ConfigureAwait(false);
    }

    private ReplicaTrafficCounts? Recalled(TeamSpaceId teamSpaceId, string document) =>
        StoredRows.ReadOrSkip(document, text => StoredReplicaCounts.CountsOf(text, teamSpaceId), skipped, "Ignored unreadable traffic counts of the database: ");
}
