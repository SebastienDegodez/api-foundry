namespace Foundry.Domain.TeamContext;

/// <summary>One entry of the journal of the assignments (A4.1): what was done, by whom and when. Appended, never rewritten.</summary>
public sealed record ApiAssignmentDecision(ApiAssignmentChange Change, ApiAssignmentTrace Trace);
