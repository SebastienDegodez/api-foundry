using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>Retrieves the audit of one contract of a team space; refused as not found when it is not the team's to see.</summary>
public sealed class RetrieveContractAuditUseCase(IOwnedAuditSources audits)
{
    public ContractAudited Retrieve(TeamSpaceId teamSpaceId, string contract) => OwnedAuditLists.One(audits, teamSpaceId, contract);
}
