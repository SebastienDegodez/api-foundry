namespace Foundry.Domain.Access;

/// <summary>The role held until now and the one held from now on; none before a role is given, or once it is withdrawn.</summary>
public sealed record RoleReplacement(SpaceRole? From, SpaceRole? To);
