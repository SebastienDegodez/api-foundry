using Foundry.Application.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Application.Shared.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract audits' port <see cref="ITeamContracts"/> answered by Test design's published query
/// <see cref="IDesignTeamContracts"/> (§11 Isolation): the contracts a team space may audit, translated from its plain records
/// into Contract audit's <see cref="TeamContracts"/>. A source that does not answer is named as unreached.
/// </summary>
public sealed class DesignTeamContracts(IDesignTeamContracts teamContracts) : ITeamContracts
{
    public TeamContracts Of(TeamSpaceId teamSpaceId)
    {
        var published = teamContracts.TeamContractsOf(teamSpaceId);
        return new TeamContracts(
            [.. published.Contracts.Select(contract => new TeamContract(contract.Source, contract.Artifact, contract.Content, contract.Owner))],
            published.Unreached,
            published.Repository);
    }
}
