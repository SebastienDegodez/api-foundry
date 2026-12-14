using System.Text.Json;
using Dapper;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The counts of each replica in the SQLite database of the instance (FR-102, FR-103, NFR-02, PRD of the portal §12): one
/// row of <c>replica_traffic_counts</c> per team space and replica, holding the very JSON document the file mode writes
/// (<see cref="FileReplicaTrafficCounts"/>), so that both modes read the same. Names and numbers only, never a value. The
/// counts of a team space are listed in the order the file mode lists their files (<c>&lt;replica&gt;.json</c>). A
/// document it cannot read (written by a later version) counts as none and is reported to <c>skipped</c>.
/// </summary>
public sealed class SqliteReplicaTrafficCounts : IReplicaTrafficCountsRepository
{
    private const string FindQuery = "SELECT document FROM replica_traffic_counts WHERE team_space = @team AND replica = @replica";
    private const string AllInQuery = "SELECT document FROM replica_traffic_counts WHERE team_space = @team ORDER BY replica || '.json'";
    private const string TeamSpacesQuery = "SELECT team_space FROM replica_traffic_counts UNION SELECT team_space FROM summed_traffic_counts";
    private const string SaveQuery =
        "INSERT INTO replica_traffic_counts (team_space, replica, document) VALUES (@team, @replica, @document) "
        + "ON CONFLICT (team_space, replica) DO UPDATE SET document = excluded.document";
    private const string RemoveQuery = "DELETE FROM replica_traffic_counts WHERE team_space = @team AND replica = @replica";

    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteReplicaTrafficCounts(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public ReplicaTrafficCounts? Find(TeamSpaceId teamSpaceId, ReplicaId replica)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(replica);
        using var connection = database.Open();
        var document = connection.QuerySingleOrDefault<string>(FindQuery, new { team = teamSpaceId.Value, replica = replica.Value });
        return document is null ? null : Recalled(teamSpaceId, document);
    }

    public async ValueTask<ReplicaTrafficCounts?> FindAsync(TeamSpaceId teamSpaceId, ReplicaId replica, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(replica);
        await using var connection = await database.OpenAsync(cancellationToken);
        var document = (await SqliteStateDatabase.RowsAsync(connection, null, FindQuery, reader => reader.GetString(0), cancellationToken,
            ("@team", teamSpaceId.Value), ("@replica", replica.Value))).SingleOrDefault();
        return document is null ? null : Recalled(teamSpaceId, document);
    }

    public IReadOnlyList<ReplicaTrafficCounts> AllIn(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return [.. connection.Query<string>(AllInQuery, new { team = teamSpaceId.Value })
            .Select(document => Recalled(teamSpaceId, document)).OfType<ReplicaTrafficCounts>()];
    }

    public async ValueTask<IReadOnlyList<ReplicaTrafficCounts>> AllInAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        var documents = await SqliteStateDatabase.RowsAsync(connection, null, AllInQuery, reader => reader.GetString(0), cancellationToken, ("@team", teamSpaceId.Value));
        return [.. documents.Select(document => Recalled(teamSpaceId, document)).OfType<ReplicaTrafficCounts>()];
    }

    /// <summary>
    /// The team spaces some replica kept counts for, also once all their counts were removed while their sum stays: as the
    /// folder of the file mode stays, the next pass sums them again and empties a sum whose counts all expired.
    /// </summary>
    public IReadOnlySet<TeamSpaceId> TeamSpaces()
    {
        using var connection = database.Open();
        return connection.Query<string>(TeamSpacesQuery).Select(team => new TeamSpaceId(team)).ToHashSet();
    }

    public async ValueTask<IReadOnlySet<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken);
        var teams = await SqliteStateDatabase.RowsAsync(connection, null, TeamSpacesQuery, reader => reader.GetString(0), cancellationToken);
        return teams.Select(team => new TeamSpaceId(team)).ToHashSet();
    }

    public void Save(ReplicaTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        var written = Written(stored);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        SqliteStateDatabase.Write(transaction, SaveQuery, ("@team", teamSpaceId.Value), ("@replica", stored.Replica), ("@document", written));
        transaction.Commit();
    }

    public async ValueTask SaveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        var written = Written(stored);
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await SqliteStateDatabase.WriteAsync(transaction, SaveQuery, cancellationToken, ("@team", teamSpaceId.Value), ("@replica", stored.Replica), ("@document", written));
        await transaction.CommitAsync(cancellationToken);
    }

    public void Remove(ReplicaTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        using var connection = database.Open();
        connection.Execute(RemoveQuery, new { team = teamSpaceId.Value, replica = stored.Replica });
    }

    public async ValueTask RemoveAsync(ReplicaTrafficCounts counts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(counts);
        var (teamSpaceId, stored) = StoredReplicaCounts.Of(counts);
        await using var connection = await database.OpenAsync(cancellationToken);
        await SqliteStateDatabase.ExecuteAsync(connection, RemoveQuery, cancellationToken, ("@team", teamSpaceId.Value), ("@replica", stored.Replica));
    }

    /// <summary>The document written for the counts of a replica: the same JSON for the synchronous and the asynchronous saves.</summary>
    private static string Written(StoredReplicaCounts stored) =>
        JsonSerializer.Serialize(stored, StoredReplicaCountsJson.Default.StoredReplicaCounts);

    /// <summary>The counts of that document of the team space; none for a document it cannot read.</summary>
    private ReplicaTrafficCounts? Recalled(TeamSpaceId teamSpaceId, string document)
    {
        try
        {
            return JsonSerializer.Deserialize(document, StoredReplicaCountsJson.Default.StoredReplicaCounts)?.Counts(teamSpaceId);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped("Ignored unreadable traffic counts of the database: " + unreadable.Message);
            return null;
        }
    }
}
