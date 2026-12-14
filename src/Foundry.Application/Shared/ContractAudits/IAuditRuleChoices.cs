using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.ContractAudits;

/// <summary>
/// Port: the audit rule choices a team space wrote in its <c>.foundry/rules/audit.yaml</c> (E1.18), read by the callers that
/// audit contracts, which apply the rule themselves (<see cref="TeamAuditChoices"/>). The port reads no rule file itself: the
/// composition root answers it through Team context's published <c>ITeamSpaceAuditRules</c>. Holds only the read; none when the
/// team space wrote none.
/// </summary>
public interface IAuditRuleChoices
{
    ValueTask<TeamAuditChoices> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
