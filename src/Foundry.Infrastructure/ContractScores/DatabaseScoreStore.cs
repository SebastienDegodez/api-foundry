using Foundry.Application.ContractScores;
using Foundry.Domain.ContractScores;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The last score of each API in the database of the instance's state, SQLite or PostgreSQL: one row of <c>contract_scores</c> per
/// API, holding the very JSON document the file mode writes (<see cref="FileScoreStore"/>), replaced by each new score.
/// </summary>
internal sealed class DatabaseScoreStore(IStateDatabase database, Action<string>? skipped = null) : IScoreStoreGateway
{
    private const string Upsert = "INSERT INTO contract_scores (api, document) VALUES (@api, @document) ON CONFLICT (api) DO UPDATE SET document = excluded.document";
    private const string Select = "SELECT document FROM contract_scores WHERE api = @api";
    private const string SelectAmong = "SELECT document FROM contract_scores WHERE api IN (";

    /// <summary>How many APIs one command names: less than what a database accepts as parameters.</summary>
    private const int AtOnce = 500;

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(ScoreHistory history, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(history);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Upsert, cancellationToken,
            ("@api", history.Last.Origin.Text.Api.Name.Value), ("@document", KeptScoreDocument.TextOf(history))).ConfigureAwait(false);
    }

    public async Task<ScoreHistory?> OfAsync(ApiName api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var documents = await StateCommands.TextsAsync(connection, null, Select, cancellationToken, ("@api", api.Value)).ConfigureAwait(false);
        return documents.Count == 0 ? null : KeptScoreDocument.Read(documents[0], skipped);
    }

    public async Task<IReadOnlyList<KeptScore>> LastOfAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<KeptScore> kept = [];
        foreach (var asked in apis.Chunk(AtOnce))
        {
            (string Name, object Value)[] names = [.. asked.Select((api, index) => ("@api" + index, (object)api.Value))];
            var documents = await StateCommands.TextsAsync(connection, null, SelectAmong + string.Join(", ", names.Select(name => name.Name)) + ")", cancellationToken, names).ConfigureAwait(false);
            kept.AddRange(documents.Select(document => KeptScoreDocument.Read(document, skipped)).OfType<ScoreHistory>().Select(history => history.Last));
        }

        return kept;
    }
}
