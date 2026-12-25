using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IOwnedApis"/>: reads Microcks, the repository owners and the APIs an administrator
/// assigned (A4.1, published by Team context), then applies the ownership rule of
/// <see cref="OwnedApi"/> (§11 Isolation). Owns no rule itself.
/// </summary>
internal sealed class OwnedApis(IMicrocksContractsGateway microcks, IRepositoryOwners owners, IContractReaderGateway reader, ITeamSpaceAssignments assignments) : IOwnedApis
{
    public async ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken)
    {
        var api = (await reader.ReadAsync(contract, cancellationToken)).Api;
        var assigned = await assignments.AssignedAsync(cancellationToken);
        assigned.OwnerOf(api.Name, ApiOwner.Common()).RequireChangeBy(teamSpaceId, api);
        await OwnedApi.RequireChangeOfAsync(teamSpaceId, api, known => OfImportedAsync(known, cancellationToken));
    }

    public async ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken) =>
        await OwnedAsync(await microcks.ImportedApisAsync(cancellationToken), cancellationToken);

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    public async ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken) =>
        await OwnedAsync(await microcks.ServedApisAsync(cancellationToken), cancellationToken);

    public async ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        OwnedApi.OfImported(await ImportedAsync(cancellationToken), api);

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => assignments.AssignedAsync(cancellationToken);

    /// <summary>The owners of the repositories the APIs name are asked at once, then the ownership rule is applied over what was asked.</summary>
    private async ValueTask<IReadOnlyList<OwnedApi>> OwnedAsync(IReadOnlyList<ImportedApi> apis, CancellationToken cancellationToken)
    {
        var asked = await owners.OwnersOfAsync([.. apis.SelectMany(api => api.Repositories.Concat(api.UnlinkedRepositories))], cancellationToken);
        var assigned = await assignments.AssignedAsync(cancellationToken);
        return [.. apis.Select(api => OwnedApi.Of(api, repository => asked[repository], assigned))];
    }
}
