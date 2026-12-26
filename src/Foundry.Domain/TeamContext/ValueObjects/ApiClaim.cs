namespace Foundry.Domain.TeamContext;

/// <summary>A claim on an API without owner (A4.4): the assignment a team space asks for.</summary>
public sealed record ApiClaim(ApiClaimId Id, ApiAssignment Wanted);
