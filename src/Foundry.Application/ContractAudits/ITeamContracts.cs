using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>
/// Port: the contracts a team space may audit, from its repository and from Microcks (§11 Isolation). Contract audits
/// read no source themselves: the composition root answers it through Test design's <c>ListTeamContractsUseCase</c>.
/// </summary>
public interface ITeamContracts
{
    TeamContracts Of(TeamSpaceId teamSpaceId);
}
