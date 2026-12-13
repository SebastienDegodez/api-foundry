using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The ruleset's port <see cref="IAuditRuleChoices"/> answered by Team context's open host service
/// <see cref="RetrieveAuditRuleChoicesUseCase"/> (E1.18): the read is delegated to it.
/// </summary>
public sealed class TeamAuditRuleChoices(RetrieveAuditRuleChoicesUseCase choices) : IAuditRuleChoices
{
    public AuditRuleChoices? Of(TeamSpaceId teamSpaceId) => choices.Retrieve(teamSpaceId);
}
