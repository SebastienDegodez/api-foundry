using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The roles of a team space (A2.2, A2.5): what the decisions of its journal, in the order they were recorded, give each
/// group. The group the space takes its name from is contributor until a decision about it says otherwise, so that a team
/// no one set up works as before; any other group has no role before it is given one.
/// </summary>
public sealed class SpaceRoles
{
    private readonly TeamSpaceId space;
    private readonly IReadOnlyList<RoleDecision> decisions;

    private SpaceRoles(TeamSpaceId space, IEnumerable<RoleDecision> decisions)
    {
        this.space = space;
        this.decisions = [.. decisions];
    }

    /// <summary>The roles these decisions, in the order they were recorded, give in this team space.</summary>
    public static SpaceRoles Of(TeamSpaceId space, IEnumerable<RoleDecision> decisions)
    {
        ArgumentNullException.ThrowIfNull(space);
        return new SpaceRoles(space, decisions);
    }

    /// <summary>The decisions, the most recent first.</summary>
    public IReadOnlyList<RoleDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>The groups that have a role, the team's own first, then by name.</summary>
    public IReadOnlyList<GroupRole> Given() =>
        [.. Groups().Select(group => RoleOf(group) is { } role ? new GroupRole(group, role) : null).OfType<GroupRole>()];

    /// <summary>The strongest role these groups give a person who belongs to them; none when none of them has one.</summary>
    public SpaceRole? StrongestOf(IEnumerable<GroupName> groups) => groups.Select(RoleOf).Max();

    /// <summary>
    /// The decision that gives this group this role, or withdraws the one it has when <paramref name="role"/> is none; no
    /// decision when it changes nothing.
    /// </summary>
    public RoleDecision? Decide(GroupName group, SpaceRole? role, RoleTrace trace) =>
        RoleOf(group) == role ? null : new RoleDecision(new RoleChange(group, new RoleReplacement(RoleOf(group), role)), trace);

    private SpaceRole? RoleOf(GroupName group) =>
        decisions.LastOrDefault(decision => decision.Change.Group == group) is { } last ? last.Change.Role.To : BeforeAnyDecision(group);

    private SpaceRole? BeforeAnyDecision(GroupName group) => group == GroupName.OfTeam(space) ? SpaceRole.Contributor : null;

    private IEnumerable<GroupName> Groups() =>
        decisions.Select(decision => decision.Change.Group).OrderBy(group => group.Value, StringComparer.Ordinal).Prepend(GroupName.OfTeam(space)).Distinct();
}
