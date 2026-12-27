using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.ContractScores;

/// <summary>
/// The documents in the database of the instance's state, SQLite or PostgreSQL: one row per API in this table of the schema, a name
/// the code alone gives, replaced by each new document.
/// </summary>
internal sealed class ApiDocumentRows(IStateDatabase database, string table) : IApiDocuments
{
    /// <summary>How many APIs one command names: less than what a database accepts as parameters.</summary>
    private const int AtOnce = 500;

    private readonly string upsert = $"INSERT INTO {table} (api, document) VALUES (@api, @document) ON CONFLICT (api) DO UPDATE SET document = excluded.document";
    private readonly string select = $"SELECT document FROM {table} WHERE api IN (";

    public async Task WriteAsync(ApiName api, string document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, upsert, cancellationToken, ("@api", api.Value), ("@document", document)).ConfigureAwait(false);
    }

    public async Task<string?> OfAsync(ApiName api, CancellationToken cancellationToken) =>
        (await AmongAsync([api], _ => { }, cancellationToken).ConfigureAwait(false)).SingleOrDefault();

    public async Task<IReadOnlyList<string>> AmongAsync(IReadOnlyCollection<ApiName> apis, Action<string> unopened, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(apis);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        List<string> documents = [];
        foreach (var asked in apis.Chunk(AtOnce))
        {
            (string Name, object Value)[] names = [.. asked.Select((api, index) => ("@api" + index, (object)api.Value))];
            documents.AddRange(await StateCommands.TextsAsync(connection, null, select + string.Join(", ", names.Select(name => name.Name)) + ")", cancellationToken, names).ConfigureAwait(false));
        }

        return documents;
    }
}
