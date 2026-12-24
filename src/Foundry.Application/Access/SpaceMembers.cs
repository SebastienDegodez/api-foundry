using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>
/// Who reads and who manages the members of a team space, their roles and their rights on its APIs (A2.2): its members read
/// them; its administrators manage them (« Members: Manage »), and so do those of the instance, so that no team space is ever
/// left without anyone to give a role. Takes its port as an argument.
/// </summary>
internal static class SpaceMembers
{
    /// <summary>Refuses, with <see cref="NotATeamSpaceMemberException"/>, a team space the caller has no role in: the same answer whether it exists or not.</summary>
    internal static void RequireReading(IUserAuthorization caller, TeamSpaceId space)
    {
        if (!caller.AdministersTheInstance())
        {
            caller.RequireTeamMember(space);
        }
    }

    /// <summary>Refuses, as <see cref="RequireReading"/>, then with <see cref="MembersManagementMissingException"/>, a caller who does not manage the members of the team space.</summary>
    internal static void RequireManagement(IUserAuthorization caller, TeamSpaceId space)
    {
        RequireReading(caller, space);
        if (!AreManagedBy(caller, space))
        {
            throw new MembersManagementMissingException(space.Value);
        }
    }

    /// <summary>Whether the caller manages the members of the team space.</summary>
    internal static bool AreManagedBy(IUserAuthorization caller, TeamSpaceId space) =>
        caller.AdministersTheInstance() || caller.AdministeredTeamSpaces().Contains(space);
}
