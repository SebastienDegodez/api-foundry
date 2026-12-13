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

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    public IReadOnlyList<OwnedApi> Served() => [.. microcks.ServedApis().Select(Owned)];

    public ApiOwner OfImported(ApiIdentity api) => OwnedApi.OfImported(Imported(), api);

    public ApiOwner OfRepository(RepositoryName repository) => owners.OwnerOf(repository);

    public void RequireChangeOf(TeamSpaceId teamSpaceId, ContractDocument contract)
    {
        var api = reader.Read(contract).Api;
        OwnedApi.KnownOwner(OfImported, api)?.RequireChangeBy(teamSpaceId, api);
    }

    private OwnedApi Owned(ImportedApi imported) => OwnedApi.Of(imported, owners.OwnerOf);
}
