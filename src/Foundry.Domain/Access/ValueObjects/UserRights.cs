using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// What a person may do (A2.2): their role in each team space they may enter, and the rights they were given there on single
/// APIs. Such a right adds to the role: it takes nothing away, and opens no team space to someone without a role in it.
/// </summary>
public sealed class UserRights
{
    private readonly IReadOnlyList<(TeamSpaceId Space, ApiRightDecision Given)> onApis;

    internal UserRights(UserRoles roles, IEnumerable<(TeamSpaceId Space, ApiRightDecision Given)> onApis)
    {
        Roles = roles;
        this.onApis = [.. onApis];
    }

    /// <summary>Their role in each team space.</summary>
    public UserRoles Roles { get; }

    /// <summary>The team spaces for which the person manages this API, if the space owns it: those they administer and those where they were given it.</summary>
    public IReadOnlyList<TeamSpaceId> SpacesManaging(ApiName api) =>
        [.. Roles.Spaces.Where(space => Roles.ManageableSpaces.Contains(space) || IsGiven(space, api, ApiRight.Manage))];

    private bool IsGiven(TeamSpaceId space, ApiName api, ApiRight right) =>
        onApis.Any(one => one.Space == space && one.Given.Change.On.Api == api && one.Given.Change.Right.To >= right);
}
