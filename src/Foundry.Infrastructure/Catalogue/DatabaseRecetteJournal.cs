using Foundry.Application.Catalogue;
using Foundry.Domain.Catalogue;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The journal of the recette addresses of the APIs in the database of the instance's state, SQLite or PostgreSQL (FR-502): one
/// row of <c>api_recette_decisions</c> per decision, in the order they were recorded, holding the very JSON line the file mode
/// appends (<see cref="FileRecetteJournal"/>); a decision of an identifier already recorded is never kept twice (the unique
/// identifier refuses it), never rewritten. A row it cannot read is skipped and reported.
/// </summary>
internal sealed class DatabaseRecetteJournal(IStateDatabase database, Action<string>? skipped = null) : IRecetteJournalGateway, IKeptRecettesGateway
{
    private const string Insert = "INSERT INTO api_recette_decisions (id, api, line) VALUES (@id, @api, @line) ON CONFLICT (id) DO NOTHING";
    private const string Select = "SELECT line FROM api_recette_decisions WHERE api = @api ORDER BY position";
    private const string SelectAll = "SELECT line FROM api_recette_decisions ORDER BY position";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task<RecetteDecisions> ReadAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return RecetteLines.DecisionsOf(await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@api", api.Value)).ConfigureAwait(false), api, skipped);
    }

    public async Task<IReadOnlyList<ApiRecetteDecision>> AboutAsync(IReadOnlySet<ApiName> apis, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return RecetteLines.DecisionsOf(await StateCommands.TextsAsync(connection, null, SelectAll, cancellationToken).ConfigureAwait(false), apis, skipped);
    }

    public async Task RecordAsync(ApiName api, RecetteDecisionId id, RecetteDecision decision, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(decision);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Insert, cancellationToken,
            ("@id", id.Text), ("@api", api.Value), ("@line", RecetteLines.LineOf(api, id, decision))).ConfigureAwait(false);
    }
}
