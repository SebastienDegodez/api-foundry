using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// The divergence decisions of every team space in the PostgreSQL database of the instance (E2.10, PRD §11 Audit, PRD of the
/// portal §12), shared by every replica: one row of <c>divergence_decisions</c> per decision, appended in position order,
/// never rewritten, with the fields and texts of a line of the file mode's journal (<see cref="DivergenceRow"/>), so that the
/// three modes read the same. A decision is checked against what the journal holds and appended in one transaction that
/// first takes the lock of the decisions of the team space (design D4): two replicas deciding at once never keep a decision
/// the journal no longer admits. A row it cannot read is skipped and reported to <c>skipped</c>. A team space reads only its
/// own decisions (§11 Isolation).
/// </summary>
internal sealed class PostgresDivergenceDecisionJournal : IDivergenceDecisionJournalGateway
{
    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a row was skipped; a warning on the standard error by default.</param>
    public PostgresDivergenceDecisionJournal(PostgresStateDatabase database, Action<string>? skipped = null)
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
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.LockAsync(transaction, PostgresLockKinds.DivergenceDecisions, teamSpaceId.Value, cancellationToken).ConfigureAwait(false);
        var rows = await PostgresStateDatabase.RowsAsync(connection, transaction, DivergenceRow.DecisionsQuery, DivergenceRow.FromReader, cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false);
        if (!admits(DivergenceRow.DecisionsOf(rows, limit, skipped)))
        {
            return false;
        }

        await PostgresStateDatabase.ExecuteInTransactionAsync(transaction, DivergenceRow.InsertQuery, cancellationToken, parameters).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async ValueTask<IReadOnlyList<DivergenceDecided>> DecisionsAsync(TeamSpaceId teamSpaceId, int limit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return DivergenceRow.DecisionsOf(await PostgresStateDatabase.RowsAsync(connection, null, DivergenceRow.DecisionsQuery, DivergenceRow.FromReader, cancellationToken,
            ("@team", teamSpaceId.Value)).ConfigureAwait(false), limit, skipped);
    }
}
