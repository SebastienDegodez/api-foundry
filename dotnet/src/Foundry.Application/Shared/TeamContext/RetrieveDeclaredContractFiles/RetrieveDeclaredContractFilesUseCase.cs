using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>The repository and files a team space declared as its contracts; none before its setup.</summary>
public sealed class RetrieveDeclaredContractFilesUseCase(ITeamSetupsGateway setups)
{
    public DeclaredContractFiles? Retrieve(TeamSpaceId teamSpaceId) =>
        setups.Setup(teamSpaceId) is { } setup ? new DeclaredContractFiles(setup.Contracts.Repository, setup.Contracts.Files) : null;
}
