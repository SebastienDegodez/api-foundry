using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>Command: an administrator of the instance refuses a claim on an API (A4.5).</summary>
public sealed record RefuseApiClaimCommand(ApiClaimId Claim);
