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
/// the file mode writes (<see cref="FileApiOperationsStore"/>) as <c>text</c>, the text of the contract in a column of its own, replaced by each pass in one statement. A
/// document it cannot read (written by a later version) counts as none and is reported to <c>skipped</c>.
/// </summary>
internal sealed class PostgresApiOperationsStore : IApiOperationsStoreGateway, IKeptConsumersGateway, IKeptContractTextsGateway, IKeptEventChannelsGateway, IKeptGraphQlGateway, IKeptGrpcGateway
{
    /// <summary>One statement, so one transaction: the contract described takes the place of the one that could not be.</summary>
    private const string WriteQuery =
        "WITH described AS (DELETE FROM undescribed_contracts WHERE api = @name) "
        + "INSERT INTO api_operations (api, version, document, contract, revision) VALUES (@name, @version, @document, @contract, @revision) "
        + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, document = excluded.document, contract = excluded.contract, revision = excluded.revision";

    private const string KeepUndescribedQuery =
        "INSERT INTO undescribed_contracts (api, version, contract) VALUES (@name, @version, @contract) "
        + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, contract = excluded.contract";

    private const string UndescribedQuery = "SELECT contract FROM undescribed_contracts WHERE api = @name AND version = @version";
    private const string ConsumersQuery = "SELECT api, document FROM api_operations";
    private const string TextQuery = "SELECT contract FROM api_operations WHERE api = @name AND version = @version AND contract IS NOT NULL";
    private const string RevisionQuery = "SELECT api, revision FROM api_operations ORDER BY api";
    private const string ReadQuery = "SELECT document FROM api_operations WHERE api = @name AND version = @version";

    private readonly PostgresStateDatabase database;
    private readonly Action<string> skipped;
    private readonly ConsumerDocuments consumers;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public PostgresApiOperationsStore(PostgresStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
        consumers = new ConsumerDocuments(this.skipped);
    }

    public async Task WriteAsync(
        ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operations);
        var document = WrittenOperations.Of(api, operations, traffic, requests).Json();
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, WriteQuery, cancellationToken,
            ("@name", api.Name.Value), ("@version", api.Version.Value), ("@document", document),
            ("@contract", (object?)operations.Text ?? DBNull.Value), ("@revision", WrittenOperations.RevisionOf(document, operations.Text))).ConfigureAwait(false);
    }

    /// <summary>A row of a table of its own: the operations kept before, and their text, are left as they are.</summary>
    public async Task KeepUndescribedAsync(ApiIdentity api, string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await PostgresStateDatabase.ExecuteAsync(connection, KeepUndescribedQuery, cancellationToken,
            ("@name", api.Name.Value), ("@version", api.Version.Value), ("@contract", text)).ConfigureAwait(false);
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

    /// <summary>The channels kept for this version of the API, read apart from its operations; none when none, or when they were kept before the channels were.</summary>
    public async Task<CatalogueChannels?> ChannelsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await KeptAsync(api, StoredOperationsJson.Default.StoredChannels, cancellationToken).ConfigureAwait(false))?.Channels;

    /// <summary>The GraphQL schema kept for this version of the API, read apart from its operations; none when none, or when they were kept before the schemas were.</summary>
    public async Task<CatalogueGraphQl?> GraphQlOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await KeptAsync(api, StoredOperationsJson.Default.StoredGraphQl, cancellationToken).ConfigureAwait(false))?.GraphQl;

    /// <summary>The contract of a gRPC service kept for this version of it, read apart from its operations; none when none, or when they were kept before the contracts were.</summary>
    public async Task<CatalogueGrpc?> GrpcOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await KeptAsync(api, StoredOperationsJson.Default.StoredGrpc, cancellationToken).ConfigureAwait(false))?.Grpc;

    /// <summary>The text of the contract kept for this version of the API, read apart from its operations; none when none, or when they were kept before the texts were.</summary>
    public Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ContractAsync(TextQuery, api, cancellationToken);

    /// <summary>The last text of this version of the API whose operations could not be described; none otherwise.</summary>
    public Task<string?> UndescribedOfAsync(ApiIdentity api, CancellationToken cancellationToken) => ContractAsync(UndescribedQuery, api, cancellationToken);

    private async Task<string?> ContractAsync(string query, ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return (await PostgresStateDatabase.RowsAsync(connection, null, query, row => row.GetString(0), cancellationToken,
            ("@name", api.Name.Value), ("@version", api.Version.Value)).ConfigureAwait(false)).SingleOrDefault();
    }

    /// <summary>The revision of each row: no document is read.</summary>
    public async Task<string> RevisionAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return string.Join('\n', await PostgresStateDatabase.RowsAsync(connection, null, RevisionQuery, row => row.GetString(0) + " " + row.GetString(1), cancellationToken).ConfigureAwait(false));
    }

    /// <summary>The services the row of each of these APIs names the caller of an operation; none when one cannot be read. Of each document the names alone are held.</summary>
    public async Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        var asked = apis.ToHashSet();
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return ConsumerDocuments.All(await PostgresStateDatabase.RowsAsync(connection, null, ConsumersQuery, row => ServicesIn(new ApiName(row.GetString(0)), row.GetString(1)), cancellationToken).ConfigureAwait(false));

        IReadOnlyList<string>? ServicesIn(ApiName api, string document) =>
            asked.Contains(api) ? consumers.ServicesIn(api, () => JsonSerializer.Deserialize(document, StoredOperationsJson.Default.StoredConsumers)) : [];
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
