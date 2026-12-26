namespace Foundry.Domain.TeamContext;

/// <summary>An outcome and its author: who claimed while it waits, who answered it, or who claimed what closed by itself.</summary>
public sealed record ApiClaimStanding(ApiClaimOutcome Outcome, ApiAssignmentTrace Trace);
