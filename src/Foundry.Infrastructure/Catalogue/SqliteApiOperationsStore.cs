using System.Text.Json;
using Dapper;
using Microsoft.Data.Sqlite;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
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
public sealed class SqliteApiOperationsStore : IApiOperationsStoreGateway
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

    public void Write(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operations);
        var written = JsonSerializer.Serialize(new StoredOperations(api.Name.Value, api.Version.Value, operations, traffic), StoredOperationsJson.Default.StoredOperations);
        using var connection = database.Open();
        using var transaction = connection.BeginTransaction();
        SqliteStateDatabase.Write(transaction,
            "INSERT INTO api_operations (api, version, document) VALUES (@name, @version, @document) "
            + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, document = excluded.document",
            ("@name", api.Name.Value), ("@version", api.Version.Value), ("@document", written));
        transaction.Commit();
    }

    public CatalogueOperationDescription? Read(ApiIdentity api) => Stored(api)?.Operations;

    public OperationsTraffic? TrafficOf(ApiIdentity api) => Stored(api)?.Traffic;

    /// <summary>
    /// The async twin of <see cref="Write"/>: the same row in one transaction, through the ADO.NET asynchronous API (Dapper.AOT
    /// does not take a command definition with a token).
    /// </summary>
    public async Task WriteAsync(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operations);
        var written = JsonSerializer.Serialize(new StoredOperations(api.Name.Value, api.Version.Value, operations, traffic), StoredOperationsJson.Default.StoredOperations);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await SqliteStateDatabase.WriteAsync(transaction,
            "INSERT INTO api_operations (api, version, document) VALUES (@name, @version, @document) "
            + "ON CONFLICT (api) DO UPDATE SET version = excluded.version, document = excluded.document",
            cancellationToken, ("@name", api.Name.Value), ("@version", api.Version.Value), ("@document", written)).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The async twin of <see cref="Read"/>: the same document, read through ADO.NET asynchronously.</summary>
    public async Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Operations;

    /// <summary>The async twin of <see cref="TrafficOf"/>: the same counts, read through ADO.NET asynchronously.</summary>
    public async Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken).ConfigureAwait(false))?.Traffic;

    /// <summary>The async twin of <see cref="Stored"/>: the same document for this version, read through ADO.NET asynchronously.</summary>
    private async Task<StoredOperations?> StoredAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        await using var connection = await database.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT document FROM api_operations WHERE api = @name AND version = @version";
        command.Parameters.AddWithValue("@name", api.Name.Value);
        command.Parameters.AddWithValue("@version", api.Version.Value);
        var document = await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) as string;
        return document is not null && Parsed(document) is { } stored && stored.Name == api.Name.Value && stored.Version == api.Version.Value
            ? stored
            : null;
    }

    /// <summary>The document kept for this version of the API; none when none was kept for this version.</summary>
    private StoredOperations? Stored(ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(api);
        using var connection = database.Open();
        var document = connection.QuerySingleOrDefault<string>("SELECT document FROM api_operations WHERE api = @name AND version = @version",
            new { name = api.Name.Value, version = api.Version.Value });
        return document is not null && Parsed(document) is { } stored && stored.Name == api.Name.Value && stored.Version == api.Version.Value
            ? stored
            : null;
    }

    private StoredOperations? Parsed(string document)
    {
        try
        {
            return JsonSerializer.Deserialize(document, StoredOperationsJson.Default.StoredOperations);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped("Ignored the unreadable operations of the database: " + unreadable.Message);
            return null;
        }
    }
}
