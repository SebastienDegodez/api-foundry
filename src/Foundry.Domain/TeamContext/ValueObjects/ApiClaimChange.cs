namespace Foundry.Domain.TeamContext;

/// <summary>What was done of which claim.</summary>
public sealed record ApiClaimChange(ApiClaimStep Step, ApiClaim Claim);
