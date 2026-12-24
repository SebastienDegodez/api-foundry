using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The role chosen for a group or a person; none to withdraw the one they have.</summary>
public sealed record RoleChoice(RoleHolder Holder, SpaceRole? Role);
