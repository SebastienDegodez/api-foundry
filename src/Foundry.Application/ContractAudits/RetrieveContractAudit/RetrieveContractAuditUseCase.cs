using Foundry.Application.Shared;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.ContractAudits;

/// <summary>Retrieves the audit of one contract of a team space; refused as not found when it is not the team's to see. Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).</summary>
public sealed class RetrieveContractAuditUseCase(IOwnedAuditSources audits, IUserAuthorization user)
{
    public async Task<ContractAudited> RetrieveAsync(TeamSpaceId teamSpaceId, string contract, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return await OwnedAuditLists.OneAsync(OwnedAuditReads.Of(audits), teamSpaceId, contract, cancellationToken);
    }
}
