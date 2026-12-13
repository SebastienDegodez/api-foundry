using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.ContractAudits;
using Foundry.Application.Design.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// Contract audits' port <see cref="ITeamContracts"/> answered by Test design's published query
/// <see cref="IDesignTeamContracts"/> (§11 Isolation): the contracts a team space may audit, translated from its plain records
/// (<see cref="PublishedTeamContracts"/>) into Contract governance's own <see cref="AuditableContracts"/>. A source that does
/// not answer is named as unreached.
/// </summary>
internal sealed class DesignTeamContracts(IDesignTeamContracts teamContracts) : ITeamContracts
{
    public AuditableContracts Of(TeamSpaceId teamSpaceId)
    {
        var published = teamContracts.TeamContractsOf(teamSpaceId);
        return new AuditableContracts(
            [.. published.Contracts.Select(contract => new AuditableContract(contract.Source, contract.Artifact, contract.Content, contract.Owner))],
            published.Unreached,
            published.Repository);
    }
}
