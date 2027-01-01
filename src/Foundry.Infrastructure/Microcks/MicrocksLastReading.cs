using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Stores;

namespace Foundry.Infrastructure.Microcks;

/// <summary>
/// The last reading of Microcks as JSON documents (<see cref="IMicrocksDocuments"/>): one for the list of its APIs, one for each
/// contract. A document that did not change is not written again. One it cannot read (written by a later version) counts as never
/// read and is reported to <c>skipped</c>: the next pass writes it again. Nothing is kept in memory.
/// </summary>
internal sealed class MicrocksLastReading(IMicrocksDocuments documents, Action<string>? skipped = null) : IMicrocksLastReadingGateway
{
    private const string Apis = "apis";

    private readonly Action<string> skipped = skipped ?? StoreFiles.Warn;

    public async Task KeepApisAsync(IReadOnlyList<ImportedApi> apis, CancellationToken cancellationToken)
    {
        await KeepAsync(Apis, JsonSerializer.Serialize([.. apis.Select(KeptApi.Of)], MicrocksLastReadingJson.Default.ListKeptApi), cancellationToken).ConfigureAwait(false);
        await documents.KeepOnlyAsync(apis.Select(api => IdOf(api.Api)).Append(Apis).ToHashSet(), cancellationToken).ConfigureAwait(false);
    }

    public Task KeepContractAsync(ApiIdentity api, ContractDocument contract, CancellationToken cancellationToken) =>
        KeepAsync(IdOf(api), JsonSerializer.Serialize(contract, MicrocksLastReadingJson.Default.ContractDocument), cancellationToken);

    public async Task<IReadOnlyList<ImportedApi>> ApisAsync(CancellationToken cancellationToken) =>
        await ReadAsync(Apis, MicrocksLastReadingJson.Default.ListKeptApi, kept => kept.Select(api => api.Api()).ToList(), cancellationToken).ConfigureAwait(false) ?? [];

    public Task<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ReadAsync(IdOf(api), MicrocksLastReadingJson.Default.ContractDocument, contract => contract, cancellationToken);

    private async Task KeepAsync(string id, string document, CancellationToken cancellationToken)
    {
        if (await documents.ReadAsync(id, cancellationToken).ConfigureAwait(false) != document)
        {
            await documents.WriteAsync(id, document, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<TRead?> ReadAsync<TKept, TRead>(string id, JsonTypeInfo<TKept> json, Func<TKept, TRead> read, CancellationToken cancellationToken)
        where TRead : class =>
        await documents.ReadAsync(id, cancellationToken).ConfigureAwait(false) is { } document
            ? StoredRows.ReadOrSkip(document, text => read(JsonSerializer.Deserialize(text, json)!), skipped, "Ignored the unreadable last reading of Microcks " + id + ": ")
            : null;

    /// <summary>Any name and version give an identifier of their own, never a path.</summary>
    private static string IdOf(ApiIdentity api) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(api.Name.Value + "\n" + api.Version.Value)));
}

/// <summary>An API of the list kept: what tells its owner and what binds its flows, never the files its importers read.</summary>
internal sealed record KeptApi(
    string Name, string Version, ImportedApiProtocol Protocol, List<string> Repositories, List<string> UnlinkedRepositories, List<string> Labels, DateTimeOffset? ImportedAt)
{
    internal static KeptApi Of(ImportedApi api) => new(
        api.Api.Name.Value, api.Api.Version.Value, api.Protocol, [.. api.Repositories.Select(repository => repository.Value)],
        [.. api.UnlinkedRepositories.Select(repository => repository.Value)], [.. api.Labels], api.ImportedAt);

    internal ImportedApi Api() => new(
        ApiIdentity.Of(Name, Version), [.. Repositories.Select(RepositoryName.Written)], Labels, [.. UnlinkedRepositories.Select(RepositoryName.Written)])
    {
        Protocol = Protocol,
        ImportedAt = ImportedAt,
    };
}

/// <summary>The JSON of the last reading of Microcks, generated at build time (Native AOT, no reflection): camel-case names.</summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, RespectRequiredConstructorParameters = true)]
[JsonSerializable(typeof(List<KeptApi>))]
[JsonSerializable(typeof(ContractDocument))]
internal sealed partial class MicrocksLastReadingJson : JsonSerializerContext;
