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
    public async ValueTask<ContractDocument> HandleAsync(RetrieveRepositoryContractQuery query, CancellationToken cancellationToken)
    {
        var reaches = (await reads.SettingsOfAsync(query.TeamSpaceId, cancellationToken)).Reaches(query.Location.Branch.Repository, () => reads.BoundTo(query.TeamSpaceId));
        return ContractDocument.OfRepository(query.Location, reaches ? await repositories.ContractAtAsync(query.Location, cancellationToken) : null);
    }
}
