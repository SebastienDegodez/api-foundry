using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamValueDiscards"/> answered by Team context's published query
/// <see cref="ITeamSpaceDiscards"/> (E4.7): the read is delegated to the query, no use case is called.
/// </summary>
public sealed class TeamValueDiscards(ITeamSpaceDiscards discards) : ITeamValueDiscards
{
    public IReadOnlyList<DiscardedValue> Discarded(TeamSpaceId teamSpaceId) => discards.DiscardedOf(teamSpaceId);

    public ValueTask<IReadOnlyList<DiscardedValue>> DiscardedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        discards.DiscardedOfAsync(teamSpaceId, cancellationToken);
}
