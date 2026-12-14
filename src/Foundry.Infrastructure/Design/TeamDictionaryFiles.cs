using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamDictionaries"/> answered by Team context's published query
/// <see cref="ITeamSpaceSettings"/> (E1.1, E2.8): the read is delegated to it.
/// </summary>
public sealed class TeamDictionaryFiles(ITeamSpaceSettings settings) : ITeamDictionaries
{
    public IReadOnlyList<DictionaryValues> Of(TeamSpaceId teamSpaceId) => settings.Dictionaries(teamSpaceId);

    public ValueTask<IReadOnlyList<DictionaryValues>> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        settings.DictionariesAsync(teamSpaceId, cancellationToken);
}
