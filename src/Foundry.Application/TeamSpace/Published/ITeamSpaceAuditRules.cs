using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's audit rules (E1.18): what a team space wrote in its
/// <c>.foundry/rules/audit.yaml</c>, as plain records. Synchronous while the downstream port it serves is. Implemented by
/// TeamSpaceAuditRules of Team context.
/// </summary>
public interface ITeamSpaceAuditRules
{
    /// <summary>Read without blocking.</summary>
    ValueTask<AuditRuleChoices?> AuditRuleChoicesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
