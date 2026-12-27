using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: a person of a team validates the claim of another one on an API (A4.6), by an assignment under its own identifier.</summary>
public sealed record ValidateOtherTeamClaimCommand(ApiAssignmentDecisionId Id, ApiClaimId Claim);
