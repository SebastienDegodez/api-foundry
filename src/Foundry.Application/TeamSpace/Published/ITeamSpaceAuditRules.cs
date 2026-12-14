using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's audit rules (E1.18): what a team space wrote in its
/// <c>.foundry/rules/audit.yaml</c>, as plain records. Synchronous while the downstream port it serves is. Implemented by
/// TeamSpaceAuditRules of Team context.
/// </summary>
public interface ITeamSpaceAuditRules
{
    /// <summary>The audit rule choices of the team space; none when it wrote none.</summary>
    AuditRuleChoices? AuditRuleChoicesOf(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="AuditRuleChoicesOf"/>.</summary>
    ValueTask<AuditRuleChoices?> AuditRuleChoicesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
