using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>Port: what a team wrote in its <c>.foundry/rules/audit.yaml</c>; none when it has no such file.</summary>
public interface ITeamAuditRulesGateway
{
    AuditRuleChoices? Read(TeamSpaceId teamSpaceId);
}
