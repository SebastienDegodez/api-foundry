using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceAuditRules"/>: the audit rule choices a team space wrote in its
/// <c>.foundry/rules/audit.yaml</c> (E1.18). No entry point: the downstream adapter of Contract audits calls it through the
/// interface.
/// </summary>
public sealed class TeamSpaceAuditRules(ITeamAuditRulesGateway rules) : ITeamSpaceAuditRules
{
    public AuditRuleChoices? AuditRuleChoicesOf(TeamSpaceId teamSpaceId) => rules.Read(teamSpaceId);

    public ValueTask<AuditRuleChoices?> AuditRuleChoicesOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        rules.ReadAsync(teamSpaceId, cancellationToken);
}
