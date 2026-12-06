using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>Lists the audits a team space may see (E1.9): its own, never another team's.</summary>
public sealed class ListContractAuditsUseCase(OwnedAudits audits)
{
    public AuditOverviewViewModel List(TeamSpaceId teamSpaceId) => audits.Overview(teamSpaceId, [], []);
}
