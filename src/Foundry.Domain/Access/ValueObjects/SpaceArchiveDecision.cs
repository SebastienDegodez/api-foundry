namespace Foundry.Domain.Access;

/// <summary>One decision of the journal of the archived team spaces (A2.2, principle 7). Appended, never rewritten.</summary>
public sealed record SpaceArchiveDecision(SpaceArchiveChange Change, RoleTrace Trace);
