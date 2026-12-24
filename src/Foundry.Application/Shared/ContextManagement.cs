using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared;

/// <summary>
/// « Team context: Manage » (A2.2): the settings of a team space decide for everyone who works in it, so only its administrators
/// change them. Administering the instance does not give it.
/// </summary>
internal static class ContextManagement
{
    /// <summary>Whether the user may change the settings of the team space.</summary>
    internal static bool ManagesContextOf(this IUserAuthorization user, TeamSpaceId teamSpaceId) =>
        user.AdministeredTeamSpaces().Contains(teamSpaceId);

    /// <summary>
    /// Refuses, as <see cref="IUserAuthorization.RequireChange(TeamSpaceId)"/>, then with
    /// <see cref="ContextManagementMissingException"/>, a user who does not manage the settings of the team space.
    /// </summary>
    internal static void RequireContextManagement(this IUserAuthorization user, TeamSpaceId teamSpaceId)
    {
        user.RequireChange(teamSpaceId);
        if (!user.ManagesContextOf(teamSpaceId))
        {
            throw new ContextManagementMissingException(teamSpaceId.Value);
        }
    }
}
