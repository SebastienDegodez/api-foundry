using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The ruleset's port <see cref="IAuditRuleChoices"/> answered by Team context's published <see cref="ITeamSpaceAuditRules"/>
/// (E1.18): the read is delegated to it.
/// </summary>
public sealed class TeamAuditRuleChoices(ITeamSpaceAuditRules rules) : IAuditRuleChoices
{
    public AuditRuleChoices? Of(TeamSpaceId teamSpaceId) => rules.AuditRuleChoicesOf(teamSpaceId);
}
