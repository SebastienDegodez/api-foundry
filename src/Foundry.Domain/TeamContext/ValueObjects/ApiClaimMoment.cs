namespace Foundry.Domain.TeamContext;

/// <summary>When a step of a claim was recorded: by whom and at which instant, and the decisions on the owners held until then.</summary>
public sealed record ApiClaimMoment(ApiAssignmentTrace Trace, OwnershipPoint Until);
