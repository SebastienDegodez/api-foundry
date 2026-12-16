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
internal sealed class SqliteContractChangeJournal : IContractChangeJournalGateway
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

    public async ValueTask RecordAsync(TeamSpaceId teamSpaceId, ContractChangeDelivered delivered, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(delivered);
        await using var connection = await database.OpenAsync(cancellationToken);
        await SqliteStateDatabase.ExecuteAsync(connection, InsertQuery, cancellationToken, ("@team", teamSpaceId.Value), ("@line", ContractChangeLine.TextOf(delivered)));
    }

    public async ValueTask<IReadOnlyList<ContractChangeDelivered>> DeliveriesAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        var lines = await SqliteStateDatabase.RowsAsync(connection, null, DeliveriesQuery, reader => reader.GetString(0), cancellationToken, ("@team", teamSpaceId.Value));
        return [.. lines.Select(line => StoredRows.ReadOrSkip(line, ContractChangeLine.DeliveredOf, skipped, "Skipped an unreadable contract change of the database: "))
            .OfType<ContractChangeDelivered>()];
    }
}
