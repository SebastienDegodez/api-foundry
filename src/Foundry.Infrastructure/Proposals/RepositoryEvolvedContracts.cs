using Foundry.Application.Catalogue.Published;
using Foundry.Application.ContractAudits.Published;
using Foundry.Application.Design.Published;
using Foundry.Application.Proposal;
using Foundry.Domain.Proposal;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.Yaml;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's port <see cref="IContractsOfTeamSpace"/> answered by the published queries of the catalogue (<see cref="ITeamSpaceApis"/>), of Test
/// design (<see cref="IDesignTeamContracts"/>, the contracts of the repository of the team space) and of the contract governance
/// (<see cref="IContractIdentities"/>, the API each one is of).
/// </summary>
#pragma warning disable CS9113 // to write
internal sealed class RepositoryEvolvedContracts(IApisOfTeamSpace apis, IDesignTeamContracts contracts, IContractIdentities identities) : IContractsOfTeamSpace
{
    public Task<IReadOnlyList<ApiName>> OwnedByAsync(TeamSpaceId space, CancellationToken cancellationToken) => apis.OwnedByAsync(space, cancellationToken);

    public Task<EvolvedContractFile?> FileOfAsync(TeamSpaceId space, ApiIdentity api, CancellationToken cancellationToken) => Task.FromResult<EvolvedContractFile?>(null);
}
