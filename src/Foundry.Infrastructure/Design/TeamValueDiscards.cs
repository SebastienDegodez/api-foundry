using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamValueDiscards"/> answered by Team context's open host services
/// <see cref="RetrieveDiscardedValuesUseCase"/> and <see cref="DiscardTeamValueUseCase"/> (E4.7): the reads and the discard
/// are delegated to them.
/// </summary>
public sealed class TeamValueDiscards(RetrieveDiscardedValuesUseCase discarded, DiscardTeamValueUseCase discard) : ITeamValueDiscards
{
    public IReadOnlyList<DiscardedValue> Discarded(TeamSpaceId teamSpaceId) => discarded.Retrieve(teamSpaceId);

    public void Discard(DiscardTeamValueCommand command) => discard.Handle(command);
}
