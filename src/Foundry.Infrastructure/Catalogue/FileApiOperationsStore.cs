using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Foundry.Application.Catalogue;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Catalogue;

/// <summary>
/// The operations of each API of the catalogue kept as files in the directory shared by the replicas
/// (<c>foundry.decisions.directory</c>), under <c>.catalogue/operations/</c>: one document per API, named by the SHA-256 of
/// its name (any name gives a file name of its own, never a path), holding the name and the version it describes, the
/// operations of that version (FR-103), the traffic counted of them, names and numbers only (EP-001-S11, NFR-02), the
/// requests of its reviewed examples (EP-001-S08), and last the names of the fields of its responses (FR-602) and the text of
/// its contract (FR-604), which a reader of the operations passes over. A document is written beside then moved in place, so that a reader sees the former or the next one whole. A document of another version than the one asked, of another name (a collision), or one it
/// cannot read (written by a later version) counts as none and the last is reported to <c>skipped</c>: the next pass
/// writes it again.
/// </summary>
internal sealed class FileApiOperationsStore : IApiOperationsStoreGateway, IKeptConsumersGateway, IKeptContractTextsGateway
{
    private const string Folder = "operations";

    private readonly string folder;
    private readonly Action<string> skipped;
    private readonly ConsumerDocuments consumers;

    /// <param name="directory">The folder shared by the replicas (<c>foundry.decisions.directory</c>).</param>
    /// <param name="skipped">Told why a document was ignored; a warning on the standard error by default.</param>
    public FileApiOperationsStore(string directory, Action<string>? skipped = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        folder = Path.Combine(Path.GetFullPath(directory), FileCatalogueStore.Folder, Folder);
        this.skipped = skipped ?? StoreFiles.Warn;
        consumers = new ConsumerDocuments(this.skipped);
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
                WrittenOperations.Of(api, operations, traffic, requests), StoredOperationsJson.Default.WrittenOperations), cancellationToken);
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

    /// <summary>The fields of the responses kept for this version of the API, read apart from its operations; none when none, or when they were kept before the fields were.</summary>
    public async Task<IReadOnlyList<CatalogueAnswer>> AnswersOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await KeptAsync(api, StoredOperationsJson.Default.StoredAnswers, cancellationToken))?.Answers ?? [];

    /// <summary>The text of the contract kept for this version of the API, read apart from its operations; none when none, or when they were kept before the texts were.</summary>
    public async Task<string?> TextOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        (await KeptAsync(api, StoredOperationsJson.Default.StoredContractText, cancellationToken))?.Text;

    /// <summary>The services the document of each of these APIs names the caller of an operation; none when one cannot be read, a link included.</summary>
    public async Task<IReadOnlyList<string>?> ConsumersAsync(IReadOnlyCollection<ApiName> apis, CancellationToken cancellationToken)
    {
        var read = new List<IReadOnlyList<string>?>();
        foreach (var api in apis)
        {
            read.Add(await ConsumersOfAsync(api, cancellationToken));
        }

        return ConsumerDocuments.All(read);
    }

    private async Task<IReadOnlyList<string>?> ConsumersOfAsync(ApiName api, CancellationToken cancellationToken)
    {
        try
        {
            var file = FileOf(api);
            StoreFiles.RefuseLinks(file);
            var document = await File.ReadAllBytesAsync(file, cancellationToken);
            return consumers.ServicesIn(api, () => JsonSerializer.Deserialize(document, StoredOperationsJson.Default.StoredConsumers));
        }
        catch (Exception missing) when (missing is FileNotFoundException or DirectoryNotFoundException)
        {
            return consumers.Nothing(api);
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return consumers.Unread(api, unreadable);
        }
    }

    private Task<StoredOperations?> StoredAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        KeptAsync(api, StoredOperationsJson.Default.StoredOperations, cancellationToken);

    /// <summary>What is read of the document kept for this version of the API, without blocking; none when none was kept for this version.</summary>
    private async Task<T?> KeptAsync<T>(ApiIdentity api, JsonTypeInfo<T> read, CancellationToken cancellationToken) where T : class, IStoredOfApi
    {
        ArgumentNullException.ThrowIfNull(api);
        var file = FileOf(api.Name);
        StoreFiles.RefuseLinks(file);
        return File.Exists(file) && await ParsedAsync(file, read, cancellationToken) is { } stored && stored.IsOf(api) ? stored : null;
    }

    private string FileOf(ApiName name) =>
        Path.Combine(folder, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(name.Value))) + ".json");

    /// <summary>
    /// The document, read without blocking. A cancellation is not an unreadable document: it goes up to the caller.
    /// </summary>
    private async Task<T?> ParsedAsync<T>(string document, JsonTypeInfo<T> read, CancellationToken cancellationToken) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize(await File.ReadAllBytesAsync(document, cancellationToken), read);
        }
        catch (Exception unreadable) when (!StoreFiles.IsFatal(unreadable) && unreadable is not OperationCanceledException)
        {
            // Stryker disable once String : log text; the call itself is the tested "skipped and told" contract
            skipped($"Ignored the unreadable operations {document}: {unreadable.Message}");
            return null;
        }
    }
}

/// <summary>What is read of the document of the operations of one API, which names the API and the version described.</summary>
internal interface IStoredOfApi
{
    string Name { get; }

    string Version { get; }

    /// <summary>Whether it describes that version of that API.</summary>
    bool IsOf(ApiIdentity api) => Name == api.Name.Value && Version == api.Version.Value;
}

/// <summary>
/// The document of the operations of one API as every page reads it: its name, the version described, its operations and the
/// traffic counted of them (EP-001-S11), none in a document written before the counts were kept, and the requests of its
/// reviewed examples (EP-001-S08), none in a document written before the requests were kept. The fields of the responses,
/// written after them, are passed over.
/// </summary>
internal sealed record StoredOperations(
    string Name, string Version, CatalogueOperationDescription Operations, OperationsTraffic? Traffic = null, IReadOnlyList<ImportedExampleRequest>? Requests = null)
    : IStoredOfApi;

/// <summary>The fields of the responses in the same document (FR-602), read alone; none in a document written before they were kept.</summary>
internal sealed record StoredAnswers(string Name, string Version, IReadOnlyList<CatalogueAnswer>? Answers = null) : IStoredOfApi;

/// <summary>The text of the contract in the same document (FR-604), read alone; none in a document written before it was kept.</summary>
internal sealed record StoredContractText(string Name, string Version, string? Text = null) : IStoredOfApi;

/// <summary>The traffic in the same document, read alone for the services it names (FR-607); none in a document written before it was kept.</summary>
internal sealed record StoredConsumers(OperationsTraffic? Traffic = null)
{
    /// <summary>The services this document names.</summary>
    internal IReadOnlyList<string> Services() => [.. (Traffic?.Operations ?? []).SelectMany(operation => operation.Consumers).Select(consumer => consumer.Service)];
}

/// <summary>The document as it is written: what every page reads, then the fields of the responses, which only a mask reads, and the text of the contract, which only the mocks of the partners are written from.</summary>
internal sealed record WrittenOperations(
    string Name, string Version, CatalogueOperationDescription Operations, OperationsTraffic Traffic, IReadOnlyList<ImportedExampleRequest> Requests,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IReadOnlyList<CatalogueAnswer>? Answers,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text)
{
    internal static WrittenOperations Of(ApiIdentity api, CatalogueOperationDescription operations, OperationsTraffic traffic, IReadOnlyList<ImportedExampleRequest> requests) =>
        new(api.Name.Value, api.Version.Value, operations, traffic, requests, operations.Answers.Count == 0 ? null : operations.Answers, operations.Text);

    /// <summary>The document, as a row of a database keeps it: typed, as Dapper.AOT does not see the JSON source generator's types.</summary>
    internal string Json() => JsonSerializer.Serialize(this, StoredOperationsJson.Default.WrittenOperations);
}

/// <summary>The JSON of the operations of an API, generated at build time (Native AOT, no reflection): camel-case names, every field required.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(StoredOperations))]
[JsonSerializable(typeof(StoredAnswers))]
[JsonSerializable(typeof(StoredContractText))]
[JsonSerializable(typeof(StoredConsumers))]
[JsonSerializable(typeof(WrittenOperations))]
internal sealed partial class StoredOperationsJson : JsonSerializerContext;
