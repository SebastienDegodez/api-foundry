using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of the links a team space declares between the operations of its contracts, in its
/// <c>.foundry/dictionaries/links.yaml</c> (E3.4), as plain records. Synchronous while the downstream port it serves is.
/// Implemented by TeamSpaceLinks of Team context.
/// </summary>
public interface ITeamSpaceLinks
{
    /// <summary>Read without blocking.</summary>
    ValueTask<TeamLinks> LinksAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
