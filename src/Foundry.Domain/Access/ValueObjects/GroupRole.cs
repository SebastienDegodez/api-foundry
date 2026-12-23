namespace Foundry.Domain.Access;

/// <summary>A group and the role its members have in a team space.</summary>
public sealed record GroupRole(GroupName Group, SpaceRole Role);
