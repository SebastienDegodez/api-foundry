using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Microcks;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="IContractOwners"/>: reads Microcks and what the team spaces hold, their repositories and the APIs assigned
/// to them (A4.1), then applies the ownership rule of <see cref="OwnedApi"/> (§11 Isolation). Owns no rule itself.
/// </summary>
internal sealed class OwnedApis(IMicrocksContractsGateway microcks, ITeamHoldings owners, IContractReaderGateway reader) : IContractOwners
{
    public async ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken)
    {
        var api = (await reader.ExampleContractAsync(contract, cancellationToken)).Api;
        (await owners.AssignedAsync(cancellationToken)).RequireLeftTo(teamSpaceId, api);
        // An API deleted from the catalogue is still the one of its team (A2.9): no other changes it meanwhile.
        await OwnedApi.RequireChangeOfAsync(teamSpaceId, api, async () => await OwnedAsync(await ContractsWithoutDeleted.WholeOf(microcks).ServedApisAsync(cancellationToken), cancellationToken));
    }

    /// <summary>The REST ones among <see cref="ServedAsync"/>: another protocol may hold the version that tells the owner of the name.</summary>
    public async ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken) =>
        [.. (await ServedAsync(cancellationToken)).Where(owned => owned.Protocol == ImportedApiProtocol.Rest)];

    /// <summary>Every API the catalogue lists (REST, Events and GraphQL), owned by the same rule, each with its protocol (FR-101).</summary>
    public async ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken)
    {
        var (all, shown) = await ContractsWithoutDeleted.ServedOfAsync(microcks, cancellationToken);
        var owned = await OwnedAsync(all, cancellationToken);
        var identities = shown.Select(api => api.Api).ToHashSet();
        return [.. owned.Where(api => identities.Contains(api.Api))];
    }

    public async ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        OwnedApi.OfImported([.. (await ServedAsync(cancellationToken)).Where(owned => owned.Protocol is ImportedApiProtocol.Rest or ImportedApiProtocol.Events)], api);

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        owners.OwnerOfAsync(repository, cancellationToken);

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => owners.AssignedAsync(cancellationToken);

    /// <summary>The owners of the repositories the APIs name are asked at once, then the ownership rule is applied over what was asked.</summary>
    private async ValueTask<IReadOnlyList<OwnedApi>> OwnedAsync(IReadOnlyList<ImportedApi> apis, CancellationToken cancellationToken)
    {
        var asked = await owners.OwnersOfAsync([.. apis.SelectMany(api => api.Repositories.Concat(api.UnlinkedRepositories))], cancellationToken);
        var assigned = await owners.AssignedAsync(cancellationToken);
        return OwnedApi.OneOwnerPerName([.. apis.Select(api => OwnedApi.Of(api, repository => asked[repository], assigned))]);
    }
}
