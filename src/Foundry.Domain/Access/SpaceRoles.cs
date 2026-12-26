using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Access;

/// <summary>
/// The roles of a team space (A2.2, A2.5): what the decisions of its journal, in the order they were recorded, give each
/// group and each person. The group the space takes its name from is contributor until a decision about it says otherwise, so that a team
/// no one set up works as before; nobody else has a role before they are given one.
/// </summary>
public sealed class SpaceRoles
{
    private readonly IReadOnlyList<RoleDecision> decisions;

    private SpaceRoles(TeamSpaceId space, IEnumerable<RoleDecision> decisions)
    {
        Space = space;
        this.decisions = [.. decisions];
    }

    /// <summary>The team space whose roles they are.</summary>
    public TeamSpaceId Space { get; }

    /// <summary>The roles these decisions, in the order they were recorded, give in this team space.</summary>
    public static SpaceRoles Of(TeamSpaceId space, IEnumerable<RoleDecision> decisions) => new(space, decisions);

    /// <summary>The decisions, the most recent first.</summary>
    public IReadOnlyList<RoleDecision> Journal() => [.. decisions.Reverse()];

    /// <summary>Who has a role: the team's own group first, then the groups, then the persons, each by name.</summary>
    public IReadOnlyList<HeldRole> Given() =>
        [.. Holders().Select(holder => RoleOf(holder) is { } role ? new HeldRole(holder, role) : null).OfType<HeldRole>()];

    /// <summary>The strongest role held by a person who is all of these, their groups and their address; none when none of them has one.</summary>
    public SpaceRole? StrongestOf(IEnumerable<RoleHolder> holders) => holders.Select(RoleOf).Max();

    /// <summary>How many times a role was given to this group or person here, whatever became of it.</summary>
    public RolesGiven GivenTo(RoleHolder holder) => new(decisions.Count(decision => decision.Change.Holder == holder && decision.Change.Role.To is not null));

    /// <summary>
    /// The decision that gives this group or person this role, or withdraws the one they have when <paramref name="role"/> is none; no
    /// decision when it changes nothing.
    /// </summary>
    public RoleDecision? Decide(RoleHolder holder, SpaceRole? role, RoleTrace trace) =>
        RoleOf(holder) == role ? null : new RoleDecision(new RoleChange(holder, new RoleReplacement(RoleOf(holder), role)), trace);

    private SpaceRole? RoleOf(RoleHolder holder) =>
        decisions.LastOrDefault(decision => decision.Change.Holder == holder) is { } last ? last.Change.Role.To : BeforeAnyDecision(holder);

    private SpaceRole? BeforeAnyDecision(RoleHolder holder) => holder == GroupName.OfTeam(Space) ? SpaceRole.Contributor : null;

    private IEnumerable<RoleHolder> Holders() =>
        decisions.Select(decision => decision.Change.Holder).OrderBy(holder => holder is PersonEmail).ThenBy(holder => holder.Value, StringComparer.Ordinal).Prepend(GroupName.OfTeam(Space)).Distinct();
}
