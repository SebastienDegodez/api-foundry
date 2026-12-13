using System.Text.Json;
using Dapper;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The last reading of Microcks of every team space in the SQLite database of the instance (FR-104, NFR-03, PRD of the
/// portal §12): one row of <c>microcks_readings</c> per team space, holding the very JSON document the file mode writes
/// (<see cref="FileMicrocksReadings"/>), replaced at each reading in one statement, so that a reader sees the former or
/// the next one whole. A document it cannot read (written by a later version) counts as no reading and is reported to
/// <c>skipped</c>: the next pass writes it again. Names and dates only, never a value of an example (NFR-02). A team space
/// reads only its own (§11 Isolation).
/// </summary>
public sealed class SqliteMicrocksReadings : IMicrocksReadingStoreGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteMicrocksReadings(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public void Write(TeamSpaceId teamSpaceId, MicrocksReading reading)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(reading);
        // Typed: Dapper.AOT does not see the JSON source generator's types, and would leave an untyped value to reflection.
        string document = JsonSerializer.Serialize(StoredReading.Of(reading), StoredReadingJson.Default.StoredReading);
        using var connection = database.Open();
        connection.Execute(
            "INSERT INTO microcks_readings (team_space, document) VALUES (@team, @document) "
            + "ON CONFLICT (team_space) DO UPDATE SET document = excluded.document",
            new { team = teamSpaceId.Value, document });
    }

    public MicrocksReading? Read(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        var document = connection.QuerySingleOrDefault<string>("SELECT document FROM microcks_readings WHERE team_space = @team", new { team = teamSpaceId.Value });
        if (document is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize(document, StoredReadingJson.Default.StoredReading)?.Reading();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Ignored the unreadable reading of Microcks of the database: " + unreadable.Message));
            return null;
        }
    }
}
