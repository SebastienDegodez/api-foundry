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

    /// <summary>The team spaces for which the person may change what is about this API: those they change as a whole and those where they were given it.</summary>
    public IReadOnlyList<TeamSpaceId> SpacesChanging(ApiName api) =>
        [.. Roles.Spaces.Where(space => Roles.ChangeableSpaces.Contains(space) || IsGiven(space, api, ApiRight.Modify))];

    /// <summary>The team spaces where the person may change something, be it a single API.</summary>
    public IReadOnlyList<TeamSpaceId> SpacesChangingAnApi =>
        [.. Roles.Spaces.Where(space => Roles.ChangeableSpaces.Contains(space) || ApisGivenToChange(space).Count > 0)];

    /// <summary>The single APIs the person was given to change in this team space, by name: none for a space they have no role in.</summary>
    public IReadOnlyList<ApiName> ApisGivenToChange(TeamSpaceId space) =>
        [.. onApis.Where(one => one.Space == space && Roles.Spaces.Contains(space) && one.Given.Change.Right.To >= ApiRight.Modify)
            .Select(one => one.Given.Change.On.Api).Distinct().OrderBy(api => api.Value, StringComparer.Ordinal)];

    /// <summary>The team spaces for which the person manages this API, if the space owns it: those they administer and those where they were given it.</summary>
    public IReadOnlyList<TeamSpaceId> SpacesManaging(ApiName api) =>
        [.. Roles.Spaces.Where(space => Roles.ManageableSpaces.Contains(space) || IsGiven(space, api, ApiRight.Manage))];

    private bool IsGiven(TeamSpaceId space, ApiName api, ApiRight right) =>
        onApis.Any(one => one.Space == space && one.Given.Change.On.Api == api && one.Given.Change.Right.To >= right);
}
