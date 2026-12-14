using Foundry.Application.Design;
using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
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
    public ApiOwner OwnerOf(RepositoryName repository) => throw new InvalidOperationException("not read on this path");

    public ValueTask<ApiOwner> OwnerOfAsync(RepositoryName repository, CancellationToken cancellationToken) => ValueTask.FromResult(OwnerOf(repository));
}

internal sealed class UnreadTeamRepositoryReads : ITeamRepositoryReads
{
    public AllowedRepositories SettingsOf(TeamSpaceId teamSpaceId) => throw new InvalidOperationException("not read on this path");

    public ValueTask<AllowedRepositories> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => throw new InvalidOperationException("not read on this path");

    public BoundRepositories BoundTo(TeamSpaceId teamSpaceId) => throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadRepositoryContracts : IRepositoryContractsGateway
{
    public ValueTask<ContractDocument?> ContractAtAsync(ContractLocation location, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractAt(location));

    public ContractDocument? ContractAt(ContractLocation location) => throw new InvalidOperationException("not read on this path");
}

internal sealed class UnreadMicrocks : IMicrocksContractsGateway
{
    public ValueTask<ContractDocument?> ContractOfAsync(ApiIdentity api, CancellationToken cancellationToken) =>
        ValueTask.FromResult<ContractDocument?>(ContractOf(api));

    public ValueTask<IReadOnlyList<ImportedApi>> ImportedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ImportedApis());

    public ValueTask<IReadOnlyList<ImportedApi>> ServedApisAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<ImportedApi>>(ServedApis());

    public IReadOnlyList<ImportedApi> ImportedApis() => throw new InvalidOperationException("not read on this path");

    public IReadOnlyList<ImportedApi> ServedApis() => throw new InvalidOperationException("not read on this path");

    public ContractDocument? ContractOf(ApiIdentity api) => throw new InvalidOperationException("not read on this path");
}

/// <summary>The scenario links of a proposal that is not a scenario one: its generation never reads a feature file.</summary>
internal sealed class UnreadScenarioLinks : IScenarioLinkSources
{
    public ScenarioMappings Mappings(TeamSpaceId teamSpaceId) => throw new InvalidOperationException("not read on this path");

    public IReadOnlyList<Scenario> Read(FeatureDocument feature) => throw new InvalidOperationException("not read on this path");

    public ValueTask<ScenarioMappings> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => ValueTask.FromResult(Mappings(teamSpaceId));

    public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) => ValueTask.FromResult(Read(feature));
}

/// <summary>The API ownership of a scenario with no owner to check: every team may change every API.</summary>
internal sealed class AdmittingOwnedApis : IOwnedApis
{
    public IReadOnlyList<OwnedApi> Imported() => [];

    public ApiOwner OfImported(ApiIdentity api) => ApiOwner.Common();

    public ApiOwner OfRepository(RepositoryName repository) => ApiOwner.Common();

    public void RequireChangeOf(TeamSpaceId teamSpaceId, ContractDocument contract)
    {
    }

    public ValueTask RequireChangeOfAsync(TeamSpaceId teamSpaceId, ContractDocument contract, CancellationToken cancellationToken) => ValueTask.CompletedTask;

    public ValueTask<IReadOnlyList<OwnedApi>> ImportedAsync(CancellationToken cancellationToken) => ValueTask.FromResult(Imported());

    public ValueTask<IReadOnlyList<OwnedApi>> ServedAsync(CancellationToken cancellationToken) => ValueTask.FromResult<IReadOnlyList<OwnedApi>>([]);

    public ValueTask<ApiOwner> OfImportedAsync(ApiIdentity api, CancellationToken cancellationToken) => ValueTask.FromResult(OfImported(api));

    public ValueTask<ApiOwner> OfRepositoryAsync(RepositoryName repository, CancellationToken cancellationToken) =>
        ValueTask.FromResult(OfRepository(repository));
}
