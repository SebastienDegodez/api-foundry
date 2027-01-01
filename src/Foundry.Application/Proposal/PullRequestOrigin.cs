using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Proposal;

/// <summary>Where a pull request comes from: what it was asked for, and the API whose proposal it delivers, none when it delivers none.</summary>
public sealed record PullRequestOrigin(PullRequestKind Kind, ApiName? Api)
{
    /// <summary>Refuses who may not ask for such a pull request in the team space, and so may not close it either.</summary>
    public void RequireRightOf(IUserAuthorization user, TeamSpaceId teamSpaceId)
    {
        if (Kind == PullRequestKind.TeamSettings)
        {
            user.RequireContextManagement(teamSpaceId);
        }
        else if (Api is { } api)
        {
            user.RequireChange(teamSpaceId, api);
        }
        else
        {
            user.RequireChange(teamSpaceId);
        }
    }
}
