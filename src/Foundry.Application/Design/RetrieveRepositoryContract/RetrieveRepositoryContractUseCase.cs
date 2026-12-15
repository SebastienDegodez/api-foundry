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
public sealed class RetrieveRepositoryContractUseCase(IRepositoryContractsGateway repositories, IDesignRepositoryReads reads)
{
    public async ValueTask<ContractDocument> HandleAsync(RetrieveRepositoryContractQuery query, CancellationToken cancellationToken)
    {
        return await ReachedRepositoryContracts.ReadAsync(reads, repositories, query.TeamSpaceId, query.Location, cancellationToken);
    }
}
