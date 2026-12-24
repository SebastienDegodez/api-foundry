namespace Foundry.Domain.Access;

/// <summary>What a decision changes: the group or the person, and the role they have in place of the one they had.</summary>
public sealed record RoleChange(RoleHolder Holder, RoleReplacement Role);
