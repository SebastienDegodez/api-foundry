using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the decisions about the partner companies, openings and masks, in the database of the instance's state, SQLite or
/// PostgreSQL (FR-601, FR-602, Q1): one row of <c>partner_decisions</c> per decision, in the order they were traced, holding the very
/// JSON line the file mode appends (<see cref="FilePartnerDecisionJournal"/>); a decision of an identifier already traced is
/// never kept twice (the unique identifier refuses it), never rewritten. One decision at a time for an API: a transaction holds them
/// (<see cref="IStateDatabase.HoldAsync"/>), so that an answer to a proposal is admitted on all that was decided before it. A row it cannot read is skipped and reported.
/// </summary>
internal sealed class DatabasePartnerDecisionJournal(IStateDatabase database, Action<string>? skipped = null) : IPartnerDecisionJournalGateway
{
    private const string Insert = "INSERT INTO partner_decisions (id, api, line) VALUES (@id, @api, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM partner_decisions ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken) =>
        PartnerDecisionLines.DecisionsOf(await LinesAsync(cancellationToken).ConfigureAwait(false), skipped);

    public async Task<PartnerMaskDecisions> ReadMasksAsync(CancellationToken cancellationToken) =>
        PartnerDecisionLines.MasksOf(await LinesAsync(cancellationToken).ConfigureAwait(false), skipped);

    public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return InsertAsync(id, decision.Api, PartnerDecisionLines.LineOf(id, decision), null, cancellationToken);
    }

    public Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, Func<PartnerDecisions, bool> admitted, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return InsertAsync(id, decision.Api, PartnerDecisionLines.LineOf(id, decision), admitted, cancellationToken);
    }

    public Task RecordAsync(PartnerDecisionId id, PartnerMaskDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        return InsertAsync(id, decision.Api, PartnerDecisionLines.LineOf(id, decision), null, cancellationToken);
    }

    private async Task<IReadOnlyList<string>> LinesAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
    }

    private async Task InsertAsync(PartnerDecisionId id, ApiName api, string line, Func<PartnerDecisions, bool>? admitted, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await database.HoldAsync(transaction, PostgresLockKinds.PartnerDecisions, api.Value, cancellationToken).ConfigureAwait(false);
        if (admitted is not null
            && !admitted(PartnerDecisionLines.DecisionsOf(await StateCommands.TextsAsync(connection, transaction, Select, cancellationToken).ConfigureAwait(false), skipped)))
        {
            return;
        }

        await StateCommands.ExecuteAsync(connection, transaction, Insert, cancellationToken, ("@id", id.Text), ("@api", api.Value), ("@line", line)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }
}
