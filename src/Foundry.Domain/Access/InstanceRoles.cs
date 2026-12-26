using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The roles decided in every team space of the instance (A2.2). A team space no decision names has the roles of one no one
/// set up: its own group is contributor.
/// </summary>
public sealed class InstanceRoles
{
    /// <summary>No role was ever decided: each team is contributor of its own space.</summary>
    public static readonly InstanceRoles Undecided = Of([]);

    private readonly IReadOnlyList<SpaceRoles> decided;

    private InstanceRoles(IEnumerable<SpaceRoles> decided)
    {
        this.decided = [.. decided];
    }

    /// <summary>The team spaces where a role was decided.</summary>
    public IReadOnlyList<TeamSpaceId> DecidedSpaces => [.. decided.Select(roles => roles.Space)];

    /// <summary>The roles of these team spaces, each named once.</summary>
    public static InstanceRoles Of(IEnumerable<SpaceRoles> decided) => new(decided);

    /// <summary>The roles of this team space, those of one no one set up when none was decided there.</summary>
    public SpaceRoles In(TeamSpaceId space) => decided.FirstOrDefault(roles => roles.Space == space) ?? SpaceRoles.Of(space, []);

    /// <summary>What a person who is all of these, their groups and their address, may do in each team space where one of them has a role.</summary>
    public UserRoles HeldBy(IReadOnlyList<RoleHolder> person) =>
        UserRoles.Of(SpacesNamedBy(person.OfType<GroupName>()).Concat(decided).DistinctBy(roles => roles.Space).Select(roles => (roles.Space, roles.StrongestOf(person))));

    /// <summary>The team spaces that take their name from one of these groups, with the roles decided there.</summary>
    private IEnumerable<SpaceRoles> SpacesNamedBy(IEnumerable<GroupName> groups) =>
        groups.Where(group => TeamSpaceId.IsTeamSpace(group.Value)).Select(group => In(new TeamSpaceId(group.Value)));
}
