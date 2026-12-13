using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITeamDictionaries"/> answered by Team context's open host service
/// <see cref="RetrieveTeamDictionariesUseCase"/> (E1.1, E2.8): the read is delegated to it.
/// </summary>
public sealed class TeamDictionaryFiles(RetrieveTeamDictionariesUseCase dictionaries) : ITeamDictionaries
{
    public IReadOnlyList<DictionaryValues> Of(TeamSpaceId teamSpaceId) => dictionaries.Retrieve(teamSpaceId);
}
