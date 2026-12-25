namespace Foundry.Domain.Access;

/// <summary>One entry of the journal of the team spaces: the space created or renamed, who decided it and when. Appended, never rewritten.</summary>
public sealed record SpaceDecision(SpaceChange Change, RoleTrace Trace);
