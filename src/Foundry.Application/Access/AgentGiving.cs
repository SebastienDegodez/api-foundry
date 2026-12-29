using Foundry.Application.Shared;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>What a person may give an agent of theirs (A6.5): never more than they have. Takes its port as an argument.</summary>
internal static class AgentGiving
{
    /// <summary>Whether the person changes something in this team space: the whole of it, or a single API.</summary>
    internal static bool MayPropose(IUserAuthorization person, TeamSpaceId space) =>
        person.ChangeableTeamSpaces().Contains(space) || person.ApisGivenToChange(space).Count > 0;

    /// <summary>Refuses to let an agent propose where the person only reads.</summary>
    internal static void RequireMayPropose(IUserAuthorization person, TeamSpaceId space)
    {
        if (!MayPropose(person, space))
        {
            throw new ReaderMayNotChangeException(space.Value);
        }
    }
}
