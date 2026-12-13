using Foundry.Application.ContractAudits;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract audits' port <see cref="ITeamContracts"/> answered by Test design's <see cref="ListTeamContractsUseCase"/>
/// (§11 Isolation): the contracts a team space may audit, from its repository and from Microcks, a source that does not
/// answer named as unreached.
/// </summary>
public sealed class DesignTeamContracts(ListTeamContractsUseCase teamContracts) : ITeamContracts
{
    public TeamContracts Of(TeamSpaceId teamSpaceId) => teamContracts.List(teamSpaceId);
}
