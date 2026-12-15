using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.Traffic;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITrafficRetention"/> answered by Team context's published query
/// <see cref="ITeamSpaceTrafficSettings"/> (§11 Données, FR-102, FR-103): the read is translated into a retention.
/// </summary>
internal sealed class TeamTrafficRetention(ITeamSpaceTrafficSettings settings) : ITrafficRetention
{
    public async ValueTask<RetentionPeriod> RetentionOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        RetentionPeriod.OfDays((await settings.SettingsOfAsync(teamSpaceId, cancellationToken)).RetentionDays);
}
