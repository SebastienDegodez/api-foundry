using Foundry.Application.Catalogue;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The « public » view of the catalogue in the database of the instance's state, SQLite or PostgreSQL (A5.2): the one row of
/// <c>public_catalogue</c>, holding the very JSON document the file mode writes (<see cref="FilePublicCatalogueStore"/>),
/// replaced whole by each projection.
/// </summary>
internal sealed class DatabasePublicCatalogueStore(IStateDatabase database, Action<string>? skipped = null) : IPublicCatalogueStoreGateway, IKeptPublicCatalogueGateway
{
    private const string Upsert = "INSERT INTO public_catalogue (id, document) VALUES (1, @document) ON CONFLICT (id) DO UPDATE SET document = excluded.document";
    private const string Select = "SELECT document FROM public_catalogue WHERE id = 1";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task WriteAsync(PublicCatalogueView view, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(view);
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await StateCommands.ExecuteAsync(connection, null, Upsert, cancellationToken, ("@document", PublicCatalogueDocument.TextOf(view))).ConfigureAwait(false);
    }

    public async Task<PublicCatalogueView?> ReadAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        var documents = await StateCommands.TextsAsync(connection, null, Select, cancellationToken).ConfigureAwait(false);
        return documents.Count == 0 ? null : PublicCatalogueDocument.Of(documents[0], skipped);
    }
}
