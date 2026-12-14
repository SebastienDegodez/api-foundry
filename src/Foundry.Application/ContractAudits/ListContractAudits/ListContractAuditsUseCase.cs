using Foundry.Application.Shared.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>Lists the audits a team space may see (E1.9): its own, never another team's.</summary>
public sealed class ListContractAuditsUseCase(IOwnedAuditSources audits)
{
    public async Task<AuditOverviewViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(audits), teamSpaceId, [], [], cancellationToken);
}
