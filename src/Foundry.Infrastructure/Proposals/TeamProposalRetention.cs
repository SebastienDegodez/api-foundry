using Foundry.Application.Proposal;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Proposals;

/// <summary>
/// Proposal's port <see cref="IProposalRetention"/> answered by Team context's published query
/// <see cref="ITeamSpaceTrafficSettings"/> (EP-008-S06 AC-03, H3): the read is translated into a retention.
/// </summary>
internal sealed class TeamProposalRetention(ITeamSpaceTrafficSettings settings) : IProposalRetention
{
    public async ValueTask<RetentionPeriod> RetentionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        RetentionPeriod.OfDays((await settings.SettingsOfAsync(teamSpaceId, cancellationToken)).RetentionDays);
}
