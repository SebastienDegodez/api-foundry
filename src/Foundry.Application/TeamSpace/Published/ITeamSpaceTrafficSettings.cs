using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's traffic settings (E2.2, E2.5, §11 Données): what a team space sets for the
/// traffic it receives, as plain records, the standard settings when it sets none. Implemented by TeamSpaceTrafficSettings
/// of Team context.
/// </summary>
public interface ITeamSpaceTrafficSettings
{
    /// <summary>The body attributes and the retention of the team space.</summary>
    ValueTask<PublishedTrafficSettings> SettingsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>Whether the team space receives traffic: on unless its team switched it off (E2.5).</summary>
    ValueTask<bool> ReceivesTrafficAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
