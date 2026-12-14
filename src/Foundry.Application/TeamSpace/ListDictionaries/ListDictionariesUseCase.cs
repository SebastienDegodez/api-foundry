using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Lists the dictionaries of a team space: reads the team space's own folder only.</summary>
public sealed class ListDictionariesUseCase(ITeamFolderGateway teamFolder)
{
    public async Task<ListDictionariesViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new([.. (await teamFolder.DictionariesAsync(teamSpaceId, cancellationToken)).Select(name => name.Value)]);
}
