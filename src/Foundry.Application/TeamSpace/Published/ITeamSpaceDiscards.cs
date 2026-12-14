using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace.Published;

/// <summary>
/// Published query interface of Team context's memory journal (E4.7): the values a team space keeps discarded for good, as
/// plain records. Synchronous while the downstream port it serves is. Implemented by TeamSpaceDiscards of Team context.
/// </summary>
public interface ITeamSpaceDiscards
{
    /// <summary>The values discarded for good, from the team memory or from the traffic, in journal order (E4.2, E4.7).</summary>
    IReadOnlyList<DiscardedValue> DiscardedOf(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="DiscardedOf"/>.</summary>
    ValueTask<IReadOnlyList<DiscardedValue>> DiscardedOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
