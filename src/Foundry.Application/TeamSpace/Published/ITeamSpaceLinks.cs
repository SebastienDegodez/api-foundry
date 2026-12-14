using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the links a team space declares between the operations of its contracts, in its
/// <c>.foundry/dictionaries/links.yaml</c> (E3.4), as plain records. Synchronous while the downstream port it serves is.
/// Implemented by TeamSpaceLinks of Team context.
/// </summary>
public interface ITeamSpaceLinks
{
    /// <summary>The links the team space declares, in file order, each entry within the bounds of the file (E3.4).</summary>
    TeamLinks Links(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Links"/>.</summary>
    ValueTask<TeamLinks> LinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
