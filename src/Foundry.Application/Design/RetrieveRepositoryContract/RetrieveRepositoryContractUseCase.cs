using Foundry.Application.Shared.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Design;

/// <summary>
/// Handles <see cref="RetrieveRepositoryContractQuery"/>: the contract file as the branch holds it (E1.1), or
/// <see cref="RepositoryContractNotFoundException"/>. Reads only. A repository the team space's settings do not allow is
/// refused before the forge is asked, with the same refusal as an absent file, so the answer never tells whether another
/// team's repository exists (§11 Isolation).
/// </summary>
public sealed class RetrieveRepositoryContractUseCase(IRepositoryContractsGateway repositories, ITeamRepositoryReads reads)
{
    public ContractDocument Handle(RetrieveRepositoryContractQuery query)
    {
        if (!RepositoryReach.Allows(reads.SettingsOf(query.TeamSpaceId), () => reads.BoundTo(query.TeamSpaceId), query.Location.Branch.Repository))
        {
            throw new RepositoryContractNotFoundException(query.Location);
        }

        return repositories.ContractAt(query.Location) ?? throw new RepositoryContractNotFoundException(query.Location);
    }
}
