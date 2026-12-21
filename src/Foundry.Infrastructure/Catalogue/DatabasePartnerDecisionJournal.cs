using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the openings of the APIs to partner companies in the database of the instance's state, SQLite or
/// PostgreSQL (FR-601, Q1): one row of <c>partner_decisions</c> per decision, in the order they were traced, holding the very
/// JSON line the file mode appends (<see cref="FilePartnerDecisionJournal"/>); a decision of an identifier already traced is
/// never kept twice (the unique identifier refuses it), never rewritten. A row it cannot read is skipped and reported.
/// </summary>
internal sealed class DatabasePartnerDecisionJournal(IStateDatabase database, Action<string>? skipped = null) : IPartnerDecisionJournalGateway
{
    private const string Insert = "INSERT INTO partner_decisions (id, api, line) VALUES (@id, @api, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM partner_decisions ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<PartnerDecisions> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var lines = await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
        return PartnerDecisionLines.DecisionsOf(lines, skipped);
    }

    public async Task RecordAsync(PartnerDecisionId id, PartnerDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@api", decision.Api.Value), ("@line", PartnerDecisionLines.LineOf(id, decision))).ConfigureAwait(false);
    }
}
