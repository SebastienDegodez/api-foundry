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

    public ApiOwner OfImported(ApiIdentity api) => OwnedApi.OfImported(Imported(), api);

    public ApiOwner OfRepository(RepositoryName repository) => owners.OwnerOf(repository);

    public void RequireChangeOf(TeamSpaceId teamSpaceId, ContractDocument contract)
    {
        var api = reader.Read(contract).Api;
        OwnedApi.RequireChangeOf(teamSpaceId, api, OfImported);
    }

    public async ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken)
    {
        var api = (await reader.ReadAsync(contract, cancellationToken)).Api;
        await OwnedApi.RequireChangeOfAsync(teamSpaceId, api, known => OfImportedAsync(known, cancellationToken));
    }

    private OwnedApi Owned(ImportedApi imported) => OwnedApi.Of(imported, owners.OwnerOf);

    // The twins answer what the sync members answer, in the thread of the caller: Microcks and the owners are read by their
    // sync ports, which the adapter never awaits (an adapter never blocks on a task).

    public ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Imported());

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    public ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<OwnedApi>>([.. microcks.ServedApis().Select(Owned)]);

    public ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(OfImported(api));

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromResult(OfRepository(repository));
}
