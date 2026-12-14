using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Foundry.Application.Catalogue;
using Foundry.Application.Shared.Contract;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The operations of each API of the catalogue kept as files in the directory shared by the replicas
/// (<c>foundry.decisions.directory</c>), under <c>.catalogue/operations/</c>: one document per API, named by the SHA-256 of
/// its name (any name gives a file name of its own, never a path), holding the name and the version it describes, the
/// operations of that version (FR-103) and the traffic counted of them, names and numbers only (EP-001-S11, NFR-02). A
/// document is written beside then moved in place, so that a reader sees the former or the next one whole. A document of another version than the one asked, of another name (a collision), or one it
/// cannot read (written by a later version) counts as none and the last is reported to <c>skipped</c>: the next pass
/// writes it again.
/// </summary>
public sealed class FileApiOperationsStore : IApiOperationsStoreGateway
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

    public void Write(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(operations);
        var file = FileOf(api.Name);
        Directory.CreateDirectory(folder);
        var gate = StoreFiles.InProcess(file);
        gate.Wait();
        try
        {
            StoreFiles.RefuseLinks(file);
            StoreFiles.Replace(file, JsonSerializer.SerializeToUtf8Bytes(
                new StoredOperations(api.Name.Value, api.Version.Value, operations, traffic), StoredOperationsJson.Default.StoredOperations));
        }
        finally
        {
            gate.Release();
        }
    }

    public CatalogueOperationDescription? Read(ApiIdentity api) => Stored(api)?.Operations;

    public OperationsTraffic? TrafficOf(ApiIdentity api) => Stored(api)?.Traffic;

    /// <summary>
    /// The async twin of <see cref="Write"/>: the same document under the same gate of the process, which is awaited rather
    /// than blocked on, and written with the asynchronous streams.
    /// </summary>
    public async Task WriteAsync(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, CancellationToken cancellationToken)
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
                new StoredOperations(api.Name.Value, api.Version.Value, operations, traffic), StoredOperationsJson.Default.StoredOperations), cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>The async twin of <see cref="Read"/>: the same document, read without blocking.</summary>
    public async Task<CatalogueOperationDescription?> ReadAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken))?.Operations;

    /// <summary>The async twin of <see cref="TrafficOf"/>: the same counts, read without blocking.</summary>
    public async Task<OperationsTraffic?> TrafficOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await StoredAsync(api, cancellationToken))?.Traffic;

    /// <summary>The document kept for this version of the API; none when none was kept for this version.</summary>
    private StoredOperations? Stored(ApiIdentity api)
    {
        ArgumentNullException.ThrowIfNull(api);
        var file = FileOf(api.Name);
        StoreFiles.RefuseLinks(file);
        return File.Exists(file) && Parsed(file) is { } stored && stored.Name == api.Name.Value && stored.Version == api.Version.Value
            ? stored
            : null;
    }

    /// <summary>The async twin of <see cref="Stored"/>: the same document for this version, read without blocking.</summary>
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

    private StoredOperations? Parsed(string document)
    {
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllBytes(document), StoredOperationsJson.Default.StoredOperations);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable))
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable operations {document}: {unreadable.Message}");
            return null;
        }
    }

    /// <summary>
    /// The async twin of <see cref="Parsed"/>: the same document, read without blocking. A cancellation is not an unreadable
    /// document: it goes up to the caller.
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
/// them (EP-001-S11), none in a document written before the counts were kept.
/// </summary>
internal sealed record StoredOperations(string Name, string Version, CatalogueOperationDescription Operations, OperationsTraffic? Traffic = null);

/// <summary>The JSON of the operations of an API, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredOperations))]
internal sealed partial class StoredOperationsJson : JsonSerializerContext;
