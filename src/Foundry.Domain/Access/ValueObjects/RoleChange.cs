namespace Foundry.Domain.Access;

/// <summary>What a decision changes: the group, and the role its members have in place of the one they had.</summary>
public sealed record RoleChange(GroupName Group, RoleReplacement Role);
