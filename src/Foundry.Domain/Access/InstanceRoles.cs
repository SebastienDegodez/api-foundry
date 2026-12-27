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
    private readonly ArchivedSpaces archived;

    private InstanceRoles(IEnumerable<SpaceRoles> decided, ArchivedSpaces archived)
    {
        this.decided = [.. decided];
        this.archived = archived;
    }

    /// <summary>The team spaces where a role was decided.</summary>
    public IReadOnlyList<TeamSpaceId> DecidedSpaces => [.. decided.Select(roles => roles.Space)];

    /// <summary>The roles of these team spaces, each named once.</summary>
    public static InstanceRoles Of(IEnumerable<SpaceRoles> decided) => new(decided, ArchivedSpaces.None);

    /// <summary>The same roles, those of the spaces archived giving nothing until they are restored (A2.2), not even to the group of their name.</summary>
    public InstanceRoles Archiving(ArchivedSpaces archived) => new(decided, archived);

    /// <summary>Whether this team space is archived.</summary>
    internal bool IsArchived(TeamSpaceId space) => archived.Contain(space);

    /// <summary>How many times a role was given to this group or person in this team space, and how many times the space was archived.</summary>
    internal RolesGiven GivenTo(TeamSpaceId space, RoleHolder holder) => In(space).GivenTo(holder) with { Archivings = archived.TimesArchived(space) };

    /// <summary>The roles of this team space, those of one no one set up when none was decided there.</summary>
    public SpaceRoles In(TeamSpaceId space) => decided.FirstOrDefault(roles => roles.Space == space) ?? SpaceRoles.Of(space, []);

    /// <summary>What a person who is all of these, their groups and their address, may do in each team space where one of them has a role.</summary>
    public UserRoles HeldBy(IReadOnlyList<RoleHolder> person) =>
        UserRoles.Of(SpacesNamedBy(person.OfType<GroupName>()).Concat(decided).DistinctBy(roles => roles.Space).Where(roles => !IsArchived(roles.Space))
            .Select(roles => (roles.Space, roles.StrongestOf(person))));

    /// <summary>The team spaces that take their name from one of these groups, with the roles decided there.</summary>
    private IEnumerable<SpaceRoles> SpacesNamedBy(IEnumerable<GroupName> groups) =>
        groups.Where(group => TeamSpaceId.IsTeamSpace(group.Value)).Select(group => In(new TeamSpaceId(group.Value)));
}
