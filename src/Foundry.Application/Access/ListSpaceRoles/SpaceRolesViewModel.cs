using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The roles of a team space as the Administration shows them: each group that has one, then the decisions, the most recent first.</summary>
public sealed record SpaceRolesViewModel(string Space, IReadOnlyList<GroupRoleViewModel> Roles, IReadOnlyList<RoleDecisionViewModel> Decisions)
{
    internal static SpaceRolesViewModel Of(string space, SpaceRoles roles) =>
        new(space, [.. roles.Given().Select(GroupRoleViewModel.Of)], [.. roles.Journal().Select(RoleDecisionViewModel.Of)]);
}

/// <summary>A group and the role its members have.</summary>
public sealed record GroupRoleViewModel(string Group, SpaceRole Role)
{
    internal static GroupRoleViewModel Of(GroupRole given) => new(given.Group.Value, given.Role);
}

/// <summary>One decision: who, when, about which group, the role replaced and the new one, none for no role.</summary>
public sealed record RoleDecisionViewModel(string Person, DateTimeOffset At, string Group, SpaceRole? From, SpaceRole? To)
{
    internal static RoleDecisionViewModel Of(RoleDecision decision) =>
        new(decision.Trace.Person, decision.Trace.At, decision.Change.Group.Value, decision.Change.Role.From, decision.Change.Role.To);
}
