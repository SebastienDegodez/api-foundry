using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the audit rule choices a team space wrote in its <c>.foundry/rules/audit.yaml</c> (E1.18), read by the ruleset the
/// contract audits use. The ruleset reads no rule file itself: the composition root answers it through Team context's
/// <c>RetrieveAuditRuleChoicesUseCase</c>. Holds only the read the ruleset makes; none when the team space wrote none.
/// </summary>
public interface IAuditRuleChoices
{
    AuditRuleChoices? Of(TeamSpaceId teamSpaceId);
}
