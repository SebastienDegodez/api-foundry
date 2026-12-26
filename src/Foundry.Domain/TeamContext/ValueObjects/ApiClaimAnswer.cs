namespace Foundry.Domain.TeamContext;

/// <summary>What validating a claim decides (A4.5): the assignment of the API to the space that claimed it, a decision like any other of the journal of the assignments, which keeps the claim it answers.</summary>
public sealed record ApiClaimAnswer(ApiClaimId Claim, ApiAssignmentDecision Decision);
