using System.Text.Json;
using Dapper;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Proposal;

/// <summary>
/// The contract changes journal of every team space in the SQLite database of the instance (E1.13, PRD §11 Audit, PRD of
/// the portal §12): one row of <c>contract_changes</c> per pull request, holding the very JSON line the file mode appends
/// (<see cref="FileContractChangeJournal"/>), in position order, never rewritten, so that both modes read the same. A row
/// it cannot read (written by a later version) is skipped and reported to <c>skipped</c>. A team space reads only its own
/// rows (§11 Isolation).
/// </summary>
public sealed class SqliteContractChangeJournal : IContractChangeJournalGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteContractChangeJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    private const string InsertQuery = "INSERT INTO contract_changes (team_space, line) VALUES (@team, @line)";
    private const string DeliveriesQuery = "SELECT line FROM contract_changes WHERE team_space = @team ORDER BY position";

    public void Record(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(delivered);
        using var connection = database.Open();
        connection.Execute(InsertQuery, new { team = teamSpaceId.Value, line = LineOf(delivered) });
    }

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(delivered);
        await using var connection = await database.OpenAsync(cancellationToken);
        await SqliteStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken, ("@team", teamSpaceId.Value), ("@line", LineOf(delivered)));
    }

    public IReadOnlyList<ContractChangeDelivered> Deliveries(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        using var connection = database.Open();
        return [.. connection.Query<string>(DeliveriesQuery, new { team = teamSpaceId.Value })
            .Select(Delivered).OfType<ContractChangeDelivered>()];
    }

    public async ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        var lines = await SqliteStateDatabase.RowsAsync(connection, null, DeliveriesQuery, reader => reader.GetString(0), cancellationToken, ("@team", teamSpaceId.Value));
        return [.. lines.Select(Delivered).OfType<ContractChangeDelivered>()];
    }

    /// <summary>The line the row holds for the delivery, typed: Dapper.AOT does not see the JSON source generator's types.</summary>
    private static string LineOf(ContractChangeDelivered delivered) =>
        JsonSerializer.Serialize(ContractChangeLine.Of(delivered), ContractChangeLineJson.Default.ContractChangeLine);

    private ContractChangeDelivered? Delivered(string line)
    {
        try
        {
            return JsonSerializer.Deserialize(line, ContractChangeLineJson.Default.ContractChangeLine)?.Delivered();
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped(Printable.Of("Skipped an unreadable contract change of the database: " + unreadable.Message));
            return null;
        }
    }
}
