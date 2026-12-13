using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the values a team space's memory keeps discarded for good (E4.7), read by Test design's dictionary proposals, and
/// the discard Test design asks for a value it proposes. Test design writes no memory journal itself: the composition root
/// answers it through Team context's published <c>ITeamSpaceDiscards</c> and <c>DiscardTeamValueUseCase</c>. Holds only the
/// reads and the discard Test design makes.
/// </summary>
public interface ITeamValueDiscards
{
    IReadOnlyList<DiscardedValue> Discarded(TeamSpaceId teamSpaceId);

    void Discard(DiscardTeamValueCommand command);
}
