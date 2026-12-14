using Foundry.Application.Shared.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IOwnedApis"/>: reads Microcks and the repository owners, then applies the ownership rule of
/// <see cref="OwnedApi"/> (§11 Isolation). Owns no rule itself.
/// </summary>
internal sealed class OwnedApis(IMicrocksContractsGateway microcks, IRepositoryOwners owners, IContractReaderGateway reader) : IOwnedApis
{
    /// <summary>Every API imported into Microcks, with its owner, its import date and its bound repositories.</summary>
    public IReadOnlyList<OwnedApi> Imported() => [.. microcks.ImportedApis().Select(Owned)];

    public ApiOwner OfRepository(RepositoryName repository) => owners.OwnerOf(repository);

    public async ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken)
    {
        var api = (await reader.ReadAsync(contract, cancellationToken)).Api;
        await OwnedApi.RequireChangeOfAsync(teamSpaceId, api, known => OfImportedAsync(known, cancellationToken));
    }

    private OwnedApi Owned(ImportedApi imported) => OwnedApi.Of(imported, owners.OwnerOf);

    public async ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken) =>
        await OwnedAsync(await microcks.ImportedApisAsync(cancellationToken), cancellationToken);

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    public async ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken) =>
        await OwnedAsync(await microcks.ServedApisAsync(cancellationToken), cancellationToken);

    public async ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        OwnedApi.OfImported(await ImportedAsync(cancellationToken), api);

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owners.OwnerOfAsync(repository, cancellationToken);

    /// <summary>The owner of each repository the APIs name is asked once, then the ownership rule is applied over what was asked.</summary>
    private async ValueTask<IReadOnlyList<OwnedApi>> OwnedAsync(IReadOnlyList<ImportedApi> apis, CancellationToken cancellationToken)
    {
        var asked = new Dictionary<RepositoryName, ApiOwner>();
        foreach (var repository in apis.SelectMany(api => api.Repositories.Concat(api.UnlinkedRepositories)).Distinct())
        {
            asked[repository] = await owners.OwnerOfAsync(repository, cancellationToken);
        }

        return [.. apis.Select(api => OwnedApi.Of(api, repository => asked[repository]))];
    }
}
