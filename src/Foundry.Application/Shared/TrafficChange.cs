using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// « Traffic: Modify » (A2.2): what the team space holds about its traffic is changed by its contributors and administrators. The
/// right given on a single API does not give it: the traffic belongs to the team space, not to one API.
/// </summary>
internal static class TrafficChange
{
    /// <summary>
    /// Refuses, with <see cref="NotATeamSpaceMemberException"/>, a user who does not belong to the team space, then, with
    /// <see cref="TrafficChangeMissingException"/>, one who only reads it.
    /// </summary>
    internal static void RequireTrafficChange(this IUserAuthorization user, TeamSpaceId teamSpaceId)
    {
        user.RequireTeamMember(teamSpaceId);
        if (!user.ChangeableTeamSpaces().Contains(teamSpaceId))
        {
            throw new TrafficChangeMissingException(teamSpaceId.Value);
        }
    }
}
