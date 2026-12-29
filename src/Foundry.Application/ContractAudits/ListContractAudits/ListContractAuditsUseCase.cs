using Foundry.Application.Shared;
using Foundry.Application.ContractAudits;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>Lists the audits a team space may see (E1.9): its own, never another team's. Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).</summary>
public sealed class ListContractAuditsUseCase(IOwnedAuditSources audits, IUserAuthorization user)
{
    public async Task<AuditOverviewViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return await OwnedAuditLists.OverviewAsync(OwnedAuditReads.Of(audits), teamSpaceId, [], [], cancellationToken);
    }
}
