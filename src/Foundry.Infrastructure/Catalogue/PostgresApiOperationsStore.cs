using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The operations of each API of the catalogue in the PostgreSQL database of the instance (FR-103, PRD of the portal §12),
/// shared by every replica: one row of <c>api_operations</c> per API name, the version described and the very JSON document
/// the file mode writes (<see cref="FileApiOperationsStore"/>) as <c>text</c>, replaced by each pass in one statement. A
/// document it cannot read (written by a later version) counts as none and is reported to <c>skipped</c>.
/// </summary>
internal sealed class PostgresApiOperationsStore : IApiOperationsStoreGateway, IKeptConsumersGateway
{
    private const string WriteQuery =
        "INSERT INTO api_operations (api, version, document) VALUES (@name, @version, @document) "
        + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, document = excluded.document";

    private const string ConsumersQuery = "SELECT document FROM api_operations";
    private const string ReadQuery = "SELECT document FROM api_operations WHERE api = @name AND version = @version";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public PostgresApiOperationsStore(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    public async Task WriteAsync(
        ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operations);
        var document = WrittenOperations.Of(api, operations, traffic, requests).Text();
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, WriteQuery, cancellationToken,
            ("@name", api.Name.Value), ("@version", api.Version.Value), ("@document", document)).ConfigureAwait(false);
    }

    public async Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Operations;

    public async Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Traffic;

    public async Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Requests ?? [];

    /// <summary>The fields of the responses, read apart from the operations; none when they were kept before the fields were.</summary>
    public async Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await KeptAsync(api, StoredOperationsJson.Default.StoredAnswers, cancellationToken).ConfigureAwait(false))?.Answers ?? [];

    /// <summary>The services every row names the caller of an operation; none when a document cannot be read.</summary>
    public async Task<IReadOnlyList<string>?> ConsumersAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await PostgresStateDatabase.RowsAsync(connection, null, ConsumersQuery, row => row.GetString(0), cancellationToken).ConfigureAwait(false);
        return StoredConsumers.NamesIn([.. documents.Select(document =>
            StoredRows.ReadOrSkip(document, text => JsonSerializer.Deserialize(text, StoredOperationsJson.Default.StoredConsumers), skipped, "Ignored the unreadable operations of the database: "))]);
    }

    private Task<StoredOperations?> StoredAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        KeptAsync(api, StoredOperationsJson.Default.StoredOperations, cancellationToken);

    /// <summary>What is read of the document kept for this version of the API; none when none was kept for this version.</summary>
    private async Task<T?> KeptAsync<T>(ApiIdentity api, JsonTypeInfo<T> read, CancellationToken cancellationToken) where T : class, IStoredOfApi
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await PostgresStateDatabase.RowsAsync(connection, null, ReadQuery, row => row.GetString(0), cancellationToken,
            ("@name", api.Name.Value), ("@version", api.Version.Value)).ConfigureAwait(false);
        return documents.SingleOrDefault() is { } document
            && StoredRows.ReadOrSkip(document, text => JsonSerializer.Deserialize(text, read), skipped, "Ignored the unreadable operations of the database: ") is { } stored
            && stored.IsOf(api)
            ? stored
            : null;
    }
}
