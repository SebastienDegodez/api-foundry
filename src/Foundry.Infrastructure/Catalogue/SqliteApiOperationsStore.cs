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
/// modes read the same; a pass replaces it. A row of another
/// version than the one asked counts as none; a document it cannot read (written by a later version) counts as none and
/// is reported to <c>skipped</c>: the next pass writes it again.
/// </summary>
internal sealed class SqliteApiOperationsStore : IApiOperationsStoreGateway, IKeptConsumersGateway
{
    private readonly SqliteStateDatabase database;
    private readonly Action<string> skipped;

    /// <param name="database">The database of the instance's state.</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public SqliteApiOperationsStore(SqliteStateDatabase database, Action<string>? skipped = null)
    {
        this.database = database ?? throw new ArgumentNullException(nameof(database));
        this.skipped = skipped ?? StoreFiles.Warn;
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
        var written = WrittenOperations.Of(api, operations, traffic, requests).Text();
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await SqliteStateDatabase.WriteAsync(transaction,
            "INSERT INTO api_operations (api, version, document) VALUES (@name, @version, @document) "
            + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, document = excluded.document",
            cancellationToken, ("@name", api.Name.Value), ("@version", api.Version.Value), ("@document", written)).ConfigureAwait(false);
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

    /// <summary>The services every row names the caller of an operation; none when a document cannot be read.</summary>
    public async Task<IReadOnlyList<string>?> ConsumersAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        var documents = await SqliteStateDatabase.RowsAsync(connection, null, "SELECT document FROM api_operations", row => row.GetString(0), cancellationToken).ConfigureAwait(false);
        return StoredConsumers.NamesIn([.. documents.Select(document =>
            StoredRows.ReadOrSkip(document, text => JsonSerializer.Deserialize(text, StoredOperationsJson.Default.StoredConsumers), skipped, "Ignored the unreadable operations of the database: "))]);
    }

    private Task<StoredOperations?> StoredAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        KeptAsync(api, StoredOperationsJson.Default.StoredOperations, cancellationToken);

    /// <summary>What is read of the document kept for this version of the API, through ADO.NET asynchronously; none when none was kept for this version.</summary>
    private async Task<T?> KeptAsync<T>(ApiIdentity api, JsonTypeInfo<T> read, CancellationToken cancellationToken) where T : class, IStoredOfApi
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT document FROM api_operations WHERE api = @name AND version = @version";
        command.Parameters.AddWithValue("@name", api.Name.Value);
        command.Parameters.AddWithValue("@version", api.Version.Value);
        return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is string document
            && StoredRows.ReadOrSkip(document, text => JsonSerializer.Deserialize(text, read), skipped, "Ignored the unreadable operations of the database: ") is { } stored
            && stored.IsOf(api)
            ? stored
            : null;
    }
}
