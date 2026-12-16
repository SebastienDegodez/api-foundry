using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;
using Microsoft.Data.Sqlite;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The divergence decisions of every team space in the SQLite database of the instance (E2.10, PRD §11 Audit, PRD of the
/// portal §12): one row of <c>divergence_decisions</c> per decision, appended in position order, never rewritten, with the
/// fields and texts of a line of the file mode's journal (<see cref="FileDivergenceDecisionJournal"/>), so that both modes
/// read the same. A decision is checked against what the journal holds and appended in one transaction that holds the
/// database's write lock: two requests deciding at once never keep a repeated decision twice. A row it cannot read (a
/// decision a later version wrote) is skipped and reported to <c>skipped</c>. A team space reads only its own decisions
/// (§11 Isolation).
/// </summary>
internal sealed class SqliteDivergenceDecisionJournal : IDivergenceDecisionJournalGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public SqliteDivergenceDecisionJournal(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async ValueTask<bool> RecordAsync(TeamSpaceId teamSpaceId, DivergenceDecided decided, int limit, Func<IReadOnlyList<DivergenceDecided>, bool> admits, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        ArgumentNullException.ThrowIfNull(decided);
        ArgumentNullException.ThrowIfNull(admits);
        var parameters = DivergenceRow.Parameters(teamSpaceId, decided);
        await using var connection = await database.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var rows = await SqliteStateDatabase.RowsAsync(connection, transaction, DivergenceRow.DecisionsQuery, DivergenceRow.FromReader, cancellationToken, ("@team", teamSpaceId.Value));
        if (!admits(DivergenceRow.DecisionsOf(rows, limit, skipped)))
        {
            return false;
        }

        await SqliteStateDatabase.WriteAsync(transaction, DivergenceRow.InsertQuery, cancellationToken, parameters);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async ValueTask<IReadOnlyList<DivergenceDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken);
        return DivergenceRow.DecisionsOf(
            await SqliteStateDatabase.RowsAsync(connection, null, DivergenceRow.DecisionsQuery, DivergenceRow.FromReader, cancellationToken, ("@team", teamSpaceId.Value)), limit, skipped);
    }
}
