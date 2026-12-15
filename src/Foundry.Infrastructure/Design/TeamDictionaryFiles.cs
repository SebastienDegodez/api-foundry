using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamDictionaries"/> answered by Team context's published query
/// <see cref="ITeamSpaceSettings"/> (E1.1, E2.8): the read is delegated to it. A dictionary it refuses as unreadable is refused
/// with Test design's own <see cref="TeamDictionaryNotReadableException"/>.
/// </summary>
internal sealed class TeamDictionaryFiles(ITeamSpaceSettings settings) : ITeamDictionaries
{
    public async ValueTask<IReadOnlyList<DictionaryValues>> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        try
        {
            return await settings.DictionariesAsync(teamSpaceId, cancellationToken);
        }
        catch (DictionaryNotReadableException unreadable)
        {
            throw new TeamDictionaryNotReadableException(unreadable.Name.Value, unreadable);
        }
    }
}
