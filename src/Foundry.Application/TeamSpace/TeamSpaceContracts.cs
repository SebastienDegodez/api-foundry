using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceContracts"/>: the repository and files a team space declared for its contracts,
/// read again on every call from its setup (§11 Isolation). No entry point: the downstream adapters of Test design and
/// Contract audits call it through the interface.
/// </summary>
public sealed class TeamSpaceContracts(ITeamSetupsGateway setups) : ITeamSpaceContracts
{
    public DeclaredContractFiles? DeclaredFilesOf(TeamSpaceId teamSpaceId) =>
        Declared(setups.Setup(teamSpaceId));

    public async ValueTask<DeclaredContractFiles?> DeclaredFilesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Declared(await setups.SetupAsync(teamSpaceId, cancellationToken));

    private static DeclaredContractFiles? Declared(TeamSetup? setup) =>
        setup is null ? null : new DeclaredContractFiles(setup.Contracts.Repository, setup.Contracts.Files);
}
