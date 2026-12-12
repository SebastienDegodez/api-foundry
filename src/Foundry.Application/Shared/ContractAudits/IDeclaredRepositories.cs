using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the repository a team space declares for its contracts, none before its setup (§11 Isolation). Contract audits
/// read no team folder themselves: the composition root answers it through Team context's
/// <c>RetrieveDeclaredContractFilesUseCase</c>.
/// </summary>
public interface IDeclaredRepositories
{
    RepositoryName? DeclaredBy(TeamSpaceId teamSpaceId);
}
