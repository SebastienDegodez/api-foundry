using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Data.Sqlite;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The operations of each API of the catalogue in the SQLite database of the instance (FR-103, PRD of the portal §12): one
/// row of <c>api_operations</c> per API name, holding the version it describes and the very JSON document the file mode
/// writes (<see cref="FileApiOperationsStore"/>), its operations and the traffic counted of them (EP-001-S11), so that both
/// modes read the same, and the text of its contract in a column of its own; a pass replaces it. A row of another
/// version than the one asked counts as none; a document it cannot read (written by a later version) counts as none and
/// is reported to <c>skipped</c>: the next pass writes it again.
/// </summary>
internal sealed class SqliteApiOperationsStore : IApiOperationsStoreGateway, IKeptConsumersGateway, IKeptContractTextsGateway, IKeptEventChannelsGateway, IKeptGraphQlGateway, IKeptGrpcGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;
    private readonly ConsumerDocuments consumers;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteApiOperationsStore(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
        consumers = new ConsumerDocuments(this.skipped);
    }

    /// <summary>
    /// Keeps the operations of this version of the API and the traffic counted of them, in place of those kept before: the
    /// same row in one transaction, through the ADO.NET asynchronous API (Dapper.AOT does not take a command definition with
    /// a token).
    /// </summary>
    public async Task WriteAsync(
        ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operations);
        var written = WrittenOperations.Of(api, operations, traffic, requests).Json();
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await SqliteStateDatabase.WriteAsync(transaction,
            "INSERT INTO api_operations (api, version, document, contract, revision) VALUES (@name, @version, @document, @contract, @revision) "
            + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, document = excluded.document, contract = excluded.contract, revision = excluded.revision",
            cancellationToken, ("@name", api.Name.Value), ("@version", api.Version.Value), ("@document", written),
            ("@contract", (object?)operations.Text ?? DBNull.Value), ("@revision", WrittenOperations.RevisionOf(written, operations.Text))).ConfigureAwait(false);
        await SqliteStateDatabase.WriteAsync(transaction, "DELETE FROM undescribed_contracts WHERE api = @name", cancellationToken, ("@name", api.Name.Value)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>A row of a table of its own: the operations kept before, and their text, are left as they are.</summary>
    public async Task KeepUndescribedAsync(ApiIdentity api, string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await SqliteStateDatabase.WriteAsync(transaction,
            "INSERT INTO undescribed_contracts (api, version, contract) VALUES (@name, @version, @contract) "
            + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, contract = excluded.contract",
            cancellationToken, ("@name", api.Name.Value), ("@version", api.Version.Value), ("@contract", text)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The operations kept for this version of the API, read through ADO.NET asynchronously; none when none were kept for this version.</summary>
    public async Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Operations;

    /// <summary>The traffic counted of the operations kept for this version of the API, read through ADO.NET asynchronously; none when none.</summary>
    public async Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Traffic;

    /// <summary>The requests of the reviewed examples kept for this version of the API, read through ADO.NET asynchronously; none when none.</summary>
    public async Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Requests ?? [];

    /// <summary>The fields of the responses kept for this version of the API, read apart from its operations; none when none, or when they were kept before the fields were.</summary>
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
    public async Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await TextAsync("SELECT contract FROM api_operations WHERE api = @name AND version = @version", api, cancellationToken).ConfigureAwait(false);

    /// <summary>The last text of this version of the API whose operations could not be described; none otherwise.</summary>
    public async Task<string?> UndescribedOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        await TextAsync("SELECT contract FROM undescribed_contracts WHERE api = @name AND version = @version", api, cancellationToken).ConfigureAwait(false);

    /// <summary>The revision of each row: no document is read.</summary>
    public async Task<string> RevisionAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return string.Join('\n', await SqliteStateDatabase.RowsAsync(connection, null, "SELECT api, revision FROM api_operations ORDER BY api", row => row.GetString(0) + " " + row.GetString(1), cancellationToken).ConfigureAwait(false));
    }

    /// <summary>The services the row of each of these APIs names the caller of an operation; none when one cannot be read. Of each document the names alone are held.</summary>
    public async Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        var asked = apis.ToHashSet();
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        return ConsumerDocuments.All(await SqliteStateDatabase.RowsAsync(connection, null, "SELECT api, document FROM api_operations", row => ServicesIn(new ApiName(row.GetString(0)), row.GetString(1)), cancellationToken).ConfigureAwait(false));

        IReadOnlyList<string>? ServicesIn(ApiName api, string document) =>
            asked.Contains(api) ? consumers.ServicesIn(api, () => JsonSerializer.Deserialize(document, StoredOperationsJson.Default.StoredConsumers)) : [];
    }

    private Task<StoredOperations?> StoredAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        KeptAsync(api, StoredOperationsJson.Default.StoredOperations, cancellationToken);

    /// <summary>What is read of the document kept for this version of the API, through ADO.NET asynchronously; none when none was kept for this version.</summary>
    private async Task<T?> KeptAsync<T>(ApiIdentity api, JsonTypeInfo<T> read, CancellationToken cancellationToken) where T : class, IStoredOfApi =>
        await TextAsync("SELECT document FROM api_operations WHERE api = @name AND version = @version", api, cancellationToken).ConfigureAwait(false) is { } document
            && StoredRows.ReadOrSkip(document, text => JsonSerializer.Deserialize(text, read), skipped, "Ignored the unreadable operations of the database: ") is { } stored
            && stored.IsOf(api)
            ? stored
            : null;

    /// <summary>The one text this query reads of the row of this version of the API; none without a row, or when the row has none.</summary>
    private async Task<string?> TextAsync(string query, ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = query;
        command.Parameters.AddWithValue("@name", api.Name.Value);
        command.Parameters.AddWithValue("@version", api.Version.Value);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
    }
}
