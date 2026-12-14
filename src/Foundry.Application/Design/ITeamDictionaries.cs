using Foundry.Application.TeamSpace.Published;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: the dictionaries of a team space, whether or not it set a seed (E1.1, E2.8), read by Test design's path patterns and
/// dictionary proposals. Test design reads no dictionary file itself: the composition root answers it through Team context's
/// published <c>ITeamSpaceSettings</c>. Holds only the read Test design makes.
/// </summary>
public interface ITeamDictionaries
{
    IReadOnlyList<DictionaryValues> Of(TeamSpaceId teamSpaceId);

    /// <summary>Async twin of <see cref="Of"/>.</summary>
    ValueTask<IReadOnlyList<DictionaryValues>> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);
}
