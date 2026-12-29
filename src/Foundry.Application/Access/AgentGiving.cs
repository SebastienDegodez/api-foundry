using Foundry.Application.Shared;
using Foundry.Domain.Access;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Access;

/// <summary>What a person may give an agent of theirs (A6.5, A6.8): never more than they have. Takes its ports as arguments.</summary>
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

    /// <summary>Whether the person manages the roles of this team space by themselves: the administration of the instance is never lent to an agent.</summary>
    internal static bool ManagesRoles(IUserAuthorization person, TeamSpaceId space) => person.AdministeredTeamSpaces().Contains(space);

    /// <summary>The APIs this team space owns and the person manages, in alphabetical order.</summary>
    internal static async Task<IReadOnlyList<ApiName>> ManagedApisAsync(ISpaceApis apis, IUserAuthorization person, TeamSpaceId space, CancellationToken cancellationToken) =>
        [.. (await apis.OwnedByAsync(space, person.TeamSpaces(), cancellationToken)).Where(api => person.ManageableTeamSpaces(api).Contains(space))];

    /// <summary>Refuses to let an agent administer what the person does not.</summary>
    internal static async Task RequireMayAdministerAsync(ISpaceApis apis, IUserAuthorization person, TeamSpaceId space, AgentCharge charge, CancellationToken cancellationToken)
    {
        if (charge.Api is { } api)
        {
            await OwnedBySpace.RequireAsync(apis, person, space, api, cancellationToken);
            if (!person.ManageableTeamSpaces(api).Contains(space))
            {
                throw new ApiManagementMissingException(space.Value);
            }
        }
        else if (!ManagesRoles(person, space))
        {
            throw new MembersManagementMissingException(space.Value);
        }
    }
}
