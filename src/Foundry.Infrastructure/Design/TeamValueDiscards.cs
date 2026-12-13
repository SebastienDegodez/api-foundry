using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamValueDiscards"/> answered by Team context's published query
/// <see cref="ITeamSpaceDiscards"/> (E4.7) and open host service <see cref="DiscardTeamValueUseCase"/>: the read is delegated
/// to the query, the discard to the use case.
/// </summary>
public sealed class TeamValueDiscards(ITeamSpaceDiscards discards, DiscardTeamValueUseCase discard) : ITeamValueDiscards
{
    public IReadOnlyList<DiscardedValue> Discarded(TeamSpaceId teamSpaceId) => discards.DiscardedOf(teamSpaceId);

    public void Discard(DiscardTeamValueCommand command) => discard.Handle(command);
}
