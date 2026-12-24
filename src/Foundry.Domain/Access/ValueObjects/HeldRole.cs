namespace Foundry.Domain.Access;

/// <summary>A group or a person, and the role they have in a team space.</summary>
public sealed record HeldRole(RoleHolder Holder, SpaceRole Role);
