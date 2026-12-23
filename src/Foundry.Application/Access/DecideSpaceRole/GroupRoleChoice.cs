using Foundry.Domain.Access;

namespace Foundry.Application.Access;

/// <summary>The role chosen for a group; none to withdraw the one it has.</summary>
public sealed record GroupRoleChoice(GroupName Group, SpaceRole? Role);
