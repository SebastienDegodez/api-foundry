using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.Design;

/// <summary>
/// Ownership ports a scenario does not read: the generation of an uploaded contract never reaches the repository reads,
/// so a call to one of these doubles means the path under test is wrong, and it fails at once.
/// </summary>
internal sealed class UnreadRepositoryOwners : IRepositoryOwners
{
    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("not read on this path");

    public ValueTask<IReadOnlyDictionary<RepositoryName, ApiOwner>> OwnersOfAsync(IReadOnlyCollection<RepositoryName> repositories, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadTeamRepositoryReads : IDesignRepositoryReads
{
    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new InvalidOperationException("not read on this path");

    public ValueTask<BoundRepositories> BoundToAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadRepositoryContracts : IRepositoryContractsGateway
{
    public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadMicrocks : IMicrocksContractsGateway
{
    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("not read on this path");

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException("not read on this path");

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        throw new InvalidOperationException("not read on this path");

}

/// <summary>The scenario links of a proposal that is not a scenario one: its generation never reads a feature file.</summary>
internal sealed class UnreadScenarioLinks : IScenarioLinkSources
{
    public ValueTask<ScenarioMappings> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new InvalidOperationException("not read on this path");

    public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => throw new InvalidOperationException("not read on this path");
}

/// <summary>The API ownership of a scenario with no owner to check: every team may change every API.</summary>
internal sealed class AdmittingOwnedApis : IOwnedApis
{
    public ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<OwnedApi>>([]);

    public ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<OwnedApi>>([]);

    public ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(ApiOwner.Common());

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromResult(ApiOwner.Common());

    public ValueTask<AssignedApis> AssignedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(AssignedApis.None);
}
