using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Handles <see cref="ListSpaceRepositoriesQuery"/> (A2.8): for an administrator of the instance alone, what the space holds, whatever
/// it comes from, and the decisions about it, the most recent first. A space nobody knows holds nothing.
/// </summary>
public sealed class ListSpaceRepositoriesUseCase(IKeptRepositoriesGateway journal, IUserAuthorization authorization)
{
    public async Task<SpaceRepositoriesViewModel> HandleAsync(ListSpaceRepositoriesQuery query, CancellationToken cancellationToken)
    {
        authorization.RequireAdministrator();
        var space = TeamSpaceId.IsTeamSpace(query.Space) ? new TeamSpaceId(query.Space!) : throw new AttachedSpaceUnknownException(query.Space ?? string.Empty);
        return SpaceRepositoriesViewModel.Of(space, await journal.ReadAsync(cancellationToken));
    }
}
