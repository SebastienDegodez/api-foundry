using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Port: the team spaces that have a folder on the instance.</summary>
public interface ITeamSpaceFoldersGateway
{
    /// <summary>The team spaces a folder is named after; none when the instance has no directory of team spaces.</summary>
    ValueTask<IReadOnlyList<TeamSpaceId>> TeamSpacesAsync(CancellationToken cancellationToken);
}
