using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The operations of each API of the catalogue kept as files in the directory shared by the replicas
/// (<c>foundry.decisions.directory</c>), under <c>.catalogue/operations/</c>: one document per API, named by the SHA-256 of
/// its name (any name gives a file name of its own, never a path), holding the name and the version it describes, the
/// operations of that version (FR-103), the traffic counted of them, names and numbers only (EP-001-S11, NFR-02), and the
/// requests of its reviewed examples (EP-001-S08). A
/// document is written beside then moved in place, so that a reader sees the former or the next one whole. A document of another version than the one asked, of another name (a collision), or one it
/// cannot read (written by a later version) counts as none and the last is reported to <c>skipped</c>: the next pass
/// writes it again.
/// </summary>
internal sealed class FileApiOperationsStore : IApiOperationsStoreGateway
{
    private const string Folder = "operations";

    private readonly string folder;
    private readonly Action<string> skipped;

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public FileApiOperationsStore(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        folder = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, Folder);
        this.skipped = skipped ?? StoreFiles.Warn;
    }

    /// <summary>
    /// Keeps the operations of this version of the API and the traffic counted of them, in place of those kept before: the
    /// same document under the same gate of the process, which is awaited rather than blocked on, and written with the
    /// asynchronous streams.
    /// </summary>
    public async Task WriteAsync(
        ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operations);
        var file = FileOf(api.Name);
        Directory.CreateDirectory(folder);
        var gate = StoreFiles.InProcess(file);
        await gate.WaitAsync(cancellationToken);
        try
        {
            StoreFiles.RefuseLinks(file);
            await StoreFiles.ReplaceAsync(file, JsonSerializer.SerializeToUtf8Bytes(
                new StoredOperations(api.Name.Value, api.Version.Value, operations, traffic, requests), StoredOperationsJson.Default.StoredOperations), cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The operations kept for this version of the API; none when none were kept for this version.</summary>
    public async Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken))?.Operations;

    /// <summary>The traffic counted of the operations kept for this version of the API; none when none, or when they were kept before the counts were.</summary>
    public async Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken))?.Traffic;

    /// <summary>The requests of the reviewed examples kept for this version of the API; none when none, or when they were kept before the requests were.</summary>
    public async Task<IReadOnlyList<ImportedExampleRequest>> ExampleRequestsOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken))?.Requests ?? [];

    /// <summary>The document kept for this version of the API, read without blocking; none when none was kept for this version.</summary>
    private async Task<StoredOperations?> StoredAsync(ApiIdentity api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);
        var file = FileOf(api.Name);
        StoreFiles.RefuseLinks(file);
        return File.Exists(file) && await ParsedAsync(file, cancellationToken) is { } stored && stored.Name == api.Name.Value && stored.Version == api.Version.Value
            ? stored
            : null;
    }

    private string FileOf(ApiName name) =>
        Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(name.Value))) + ".json");

    /// <summary>
    /// The document, read without blocking. A cancellation is not an unreadable document: it goes up to the caller.
    /// </summary>
    private async Task<StoredOperations?> ParsedAsync(string document, CancellationToken cancellationToken)
    {
        try
        {
            return JsonSerializer.Deserialize(await File.ReadAllBytesAsync(document, cancellationToken), StoredOperationsJson.Default.StoredOperations);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable) && unreadable is not OperationCanceledException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable operations {document}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>
/// The document of the operations of one API: its name, the version described, its operations and the traffic counted of
/// them (EP-001-S11), none in a document written before the counts were kept, and the requests of its reviewed examples
/// (EP-001-S08), none in a document written before the requests were kept.
/// </summary>
internal sealed record StoredOperations(
    string Name, string Version, CatalogueOperationDescription Operations, OperationsTraffic? Traffic = null, IReadOnlyList<ImportedExampleRequest>? Requests = null)
{
    /// <summary>The document, as a row of a database keeps it: typed, as Dapper.AOT does not see the JSON source generator's types.</summary>
    internal string Text() => JsonSerializer.Serialize(this, StoredOperationsJson.Default.StoredOperations);

    /// <summary>The operations a document keeps for that version of the API; none when it keeps another one.</summary>
    internal static StoredOperations? Of(string document, ApiIdentity api) =>
        JsonSerializer.Deserialize(document, StoredOperationsJson.Default.StoredOperations) is { } stored
            && stored.Name == api.Name.Value && stored.Version == api.Version.Value
            ? stored
            : null;
}

/// <summary>The JSON of the operations of an API, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredOperations))]
internal sealed partial class StoredOperationsJson : JsonSerializerContext;
