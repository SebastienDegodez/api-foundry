namespace Foundry.Domain.TeamContext;

/// <summary>When a step of a claim was recorded: by whom and at which instant, and where the claim stood then.</summary>
public sealed record ApiClaimMoment(ApiAssignmentTrace Trace, ApiClaimPoint Until);
