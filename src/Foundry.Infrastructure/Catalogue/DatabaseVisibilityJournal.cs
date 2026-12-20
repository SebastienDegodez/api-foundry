using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the visibility of the APIs in the database of the instance's state, SQLite or PostgreSQL (A5.2): one row of
/// <c>api_visibility_decisions</c> per decision, in the order they were recorded, holding the very JSON line the file mode
/// appends (<see cref="FileVisibilityJournal"/>); a decision of an identifier already recorded is never kept twice (the
/// unique identifier refuses it), never rewritten. A row it cannot read is skipped and reported.
/// </summary>
internal sealed class DatabaseVisibilityJournal(IStateDatabase database, Action<string>? skipped = null) : IApiVisibilityJournalGateway, IKeptVisibilitiesGateway
{
    private const string Insert = "INSERT INTO api_visibility_decisions (id, api, line) VALUES (@id, @api, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM api_visibility_decisions WHERE api = @api ORDER BY position";

    private const string SelectAll = "SELECT line FROM api_visibility_decisions ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<VisibilityDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var lines = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@api", api.Value)).ConfigureAwait(false);
        return VisibilityLines.DecisionsOf(lines, api, skipped);
    }

    public async Task<PrivateApis> PrivateApisAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return VisibilityLines.PrivateOf(await StateCommands.TextsAsync(connection, null, SelectAll, cancellationToken).ConfigureAwait(false), skipped);
    }

    public async Task RecordAsync(ApiName api, VisibilityDecisionId id, VisibilityDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@api", api.Value), ("@line", VisibilityLines.LineOf(api, id, decision))).ConfigureAwait(false);
    }
}
