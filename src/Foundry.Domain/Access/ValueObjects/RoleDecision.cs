namespace Foundry.Domain.Access;

/// <summary>
/// One entry of the journal of the roles of a team space: the role a group or a person has from now on, who decided it and when.
/// Appended, never rewritten.
/// </summary>
public sealed record RoleDecision(RoleChange Change, RoleTrace Trace);
