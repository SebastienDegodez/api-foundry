using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>The audit rule choices of a team space; none when it wrote none.</summary>
public sealed class RetrieveAuditRuleChoicesUseCase(ITeamAuditRulesGateway rules)
{
    public AuditRuleChoices? Retrieve(TeamSpaceId teamSpaceId) => rules.Read(teamSpaceId);
}
