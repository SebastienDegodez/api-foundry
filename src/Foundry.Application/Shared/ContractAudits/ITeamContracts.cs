using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the contracts a team space may audit, from its repository and from Microcks (§11 Isolation). Contract audits
/// read no source themselves: the composition root answers it through Test design's published query
/// <c>IDesignTeamContracts</c>, whose answer the adapter translates into <see cref="AuditableContracts"/>.
/// </summary>
public interface ITeamContracts
{
    AuditableContracts Of(TeamSpaceId teamSpaceId);
}
