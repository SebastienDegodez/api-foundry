using Foundry.Application.Shared.ContractAudits;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Contract;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.ContractAudits;

/// <summary>
/// The port <see cref="IAuditRuleChoices"/> answered by Team context's published <see cref="ITeamSpaceAuditRules"/> (E1.18):
/// the read is delegated to it, and what it answers is carried as a <see cref="TeamAuditChoices"/>, decided by none.
/// </summary>
public sealed class TeamAuditRuleChoices(ITeamSpaceAuditRules rules) : IAuditRuleChoices
{
    public async ValueTask<TeamAuditChoices> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        await rules.AuditRuleChoicesOfAsync(teamSpaceId, cancellationToken) is { } written
            ? TeamAuditChoices.Written(written.Version, written.Sets, written.Levels)
            : TeamAuditChoices.None();
}
