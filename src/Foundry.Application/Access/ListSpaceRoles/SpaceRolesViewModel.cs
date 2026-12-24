using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The roles of a team space as the Administration shows them: whether the caller may change them, each group and each person that has one, then the decisions, the most recent first.</summary>
public sealed record SpaceRolesViewModel(string Space, bool Manageable, IReadOnlyList<HeldRoleViewModel> Roles, IReadOnlyList<RoleDecisionViewModel> Decisions)
{
    internal static SpaceRolesViewModel Of(string space, bool manageable, SpaceRoles roles) =>
        new(space, manageable, [.. roles.Given().Select(HeldRoleViewModel.Of)], [.. roles.Journal().Select(RoleDecisionViewModel.Of)]);
}

/// <summary>A group, by its name, or a person, by their address, and their role.</summary>
public sealed record HeldRoleViewModel(RoleHolderKind Kind, string Name, SpaceRole Role)
{
    internal static HeldRoleViewModel Of(HeldRole given) => new(RoleHolderKinds.Of(given.Holder), given.Holder.Value, given.Role);
}

/// <summary>One decision: who, when, about whom, the role replaced and the new one, none for no role.</summary>
public sealed record RoleDecisionViewModel(string Person, DateTimeOffset At, RoleHolderKind Kind, string Name, SpaceRole? From, SpaceRole? To)
{
    internal static RoleDecisionViewModel Of(RoleDecision decision) =>
        new(decision.Trace.Person, decision.Trace.At, RoleHolderKinds.Of(decision.Change.Holder), decision.Change.Holder.Value, decision.Change.Role.From, decision.Change.Role.To);
}
