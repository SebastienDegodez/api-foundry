using System.Text.Json;
using Dapper;
using Foundry.Application.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The sum of the counts of every replica in the SQLite database of the instance (FR-102, FR-103, PRD of the portal §12):
/// one row of <c>summed_traffic_counts</c> per team space, holding the very JSON document the file mode writes
/// (<see cref="FileSummedTrafficCounts"/>), replaced by each pass. Names and numbers only. A document it cannot read
/// (written by a later version) counts as none and is reported to <c>skipped</c>: the next pass writes it again.
/// </summary>
public sealed class SqliteSummedTrafficCounts : ISummedTrafficCountsGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteSummedTrafficCounts(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public SummedTrafficCounts? Read(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        var document = connection.QuerySingleOrDefault<string>("SELECT document FROM summed_traffic_counts WHERE team_space = @team", new { team = teamSpaceId.Value });
        if (document is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(document, StoredTrafficSumJson.Default.StoredTrafficSum)?.Sum();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped("Ignored unreadable summed traffic counts of the database: " + unreadable.Message);
            return null;
        }
    }

    public void Write(TeamSpaceId teamSpaceId, SummedTrafficCounts counts)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(counts);
        var written = JsonSerializer.Serialize(StoredTrafficSum.Of(counts), StoredTrafficSumJson.Default.StoredTrafficSum);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        SqliteStateDatabase.Write(transaction,
            "INSERT INTO summed_traffic_counts (team_space, document) VALUES (@team, @document) ON CONFLICT (team_space) DO UPDATE SET document = excluded.document",
            ("@team", teamSpaceId.Value), ("@document", written));
        transaction.Commit();
    }
}
