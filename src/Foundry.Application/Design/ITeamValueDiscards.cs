using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the values a team space's memory keeps discarded for good (E4.7), read by Test design's dictionary proposals. Test
/// design writes no memory journal itself: the endpoint sends Team context's <c>DiscardTeamValueCommand</c> for a value the
/// query <c>ListDictionaryProposalsUseCase.Proposed</c> answers, and the composition root answers this port through Team
/// context's published <c>ITeamSpaceDiscards</c>.
/// </summary>
public interface ITeamValueDiscards
{
    IReadOnlyList<DiscardedValue> Discarded(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Discarded"/>.</summary>
    ValueTask<IReadOnlyList<DiscardedValue>> DiscardedAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
