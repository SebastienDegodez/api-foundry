using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>Lists the dictionaries of a team space: reads the team space's own folder only. Only a member of the team space reads it (<see cref="NotATeamSpaceMemberException"/>).</summary>
public sealed class ListDictionariesUseCase(ITeamFolderGateway teamFolder, IUserAuthorization user)
{
    public async Task<ListDictionariesViewModel> ListAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        user.RequireTeamMember(teamSpaceId);
        return new([.. (await teamFolder.DictionariesAsync(teamSpaceId, cancellationToken)).Select(name => name.Value)]);
    }
}
