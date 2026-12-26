using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// Command: an administrator of the instance validates a claim on an API (A4.5), by an assignment under its own identifier;
/// <paramref name="Read"/>, the partner companies they read it is open to and confirmed, none the first time (A4.3).
/// </summary>
public sealed record ValidateApiClaimCommand(ApiAssignmentDecisionId Id, ApiClaimId Claim, PartnersRead Read);
