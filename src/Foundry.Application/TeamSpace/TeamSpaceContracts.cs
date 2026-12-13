using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceContracts"/>: the repository and files a team space declared for its contracts,
/// read again on every call from its setup (§11 Isolation). No entry point: the downstream adapters of Test design and
/// Contract audits call it through the interface.
/// </summary>
public sealed class TeamSpaceContracts(ITeamSetupsGateway setups) : ITeamSpaceContracts
{
    public DeclaredContractFiles? DeclaredFilesOf(TeamSpaceId teamSpaceId) =>
        setups.Setup(teamSpaceId) is { } setup ? new DeclaredContractFiles(setup.Contracts.Repository, setup.Contracts.Files) : null;
}
